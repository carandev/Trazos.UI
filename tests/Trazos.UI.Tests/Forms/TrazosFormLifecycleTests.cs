using System;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Trazos.UI.Components;
using Trazos.UI.Tests.Fixtures;

namespace Trazos.UI.Tests.Forms;

public class TrazosFormLifecycleTests : BunitContext
{
    private static int CountTrazosFormHandlers(EditContext editContext)
    {
        var field = typeof(EditContext)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .FirstOrDefault(f => f.FieldType == typeof(EventHandler<ValidationStateChangedEventArgs>));

        Assert.NotNull(field);
        var handler = (Delegate?)field!.GetValue(editContext);
        if (handler is null)
        {
            return 0;
        }

        return handler.GetInvocationList().Count(d => d.Target is TrazosForm);
    }

    [Fact]
    public void Subscribes_once_and_does_not_double_subscribe_after_rerenders()
    {
        var model = new ProfileModel();
        var editContext = new EditContext(model);
        var childRenders = 0;

        var cut = Render<TrazosForm>(p => p
            .Add(x => x.EditContext, editContext)
            .Add(x => x.ChildContent, _ => builder =>
            {
                childRenders++;
            }));

        Assert.Equal(1, CountTrazosFormHandlers(editContext));

        cut.Render(p => p
            .Add(x => x.EditContext, editContext)
            .Add(x => x.Class, "updated"));

        cut.Render(p => p
            .Add(x => x.EditContext, editContext)
            .Add(x => x.Class, "updated-again"));

        Assert.Equal(1, CountTrazosFormHandlers(editContext));

        var before = childRenders;
        cut.InvokeAsync(() => editContext.NotifyValidationStateChanged());
        Assert.Equal(before + 1, childRenders);
    }

    [Fact]
    public void Detaches_previous_EditContext_when_EditContext_is_swapped()
    {
        var context1 = new EditContext(new ProfileModel());
        var context2 = new EditContext(new ProfileModel());
        var childRenders = 0;

        var cut = Render<TrazosForm>(p => p
            .Add(x => x.EditContext, context1)
            .Add(x => x.ChildContent, _ => builder =>
            {
                childRenders++;
            }));

        Assert.Equal(1, CountTrazosFormHandlers(context1));
        Assert.Equal(0, CountTrazosFormHandlers(context2));

        cut.Render(p => p
            .Add(x => x.EditContext, context2));

        Assert.Equal(0, CountTrazosFormHandlers(context1));
        Assert.Equal(1, CountTrazosFormHandlers(context2));

        var afterSwap = childRenders;
        cut.InvokeAsync(() => context1.NotifyValidationStateChanged());
        Assert.Equal(afterSwap, childRenders);

        cut.InvokeAsync(() => context2.NotifyValidationStateChanged());
        Assert.Equal(afterSwap + 1, childRenders);
    }

    [Fact]
    public void Detaches_previous_owned_EditContext_when_Model_is_replaced()
    {
        var model1 = new ProfileModel();
        var model2 = new ProfileModel();
        EditContext? captured1 = null;
        EditContext? captured2 = null;
        var childRenders = 0;

        var cut = Render<TrazosForm>(p => p
            .Add(x => x.Model, model1)
            .Add(x => x.ChildContent, ctx => builder =>
            {
                childRenders++;
                if (ReferenceEquals(ctx.Model, model1))
                {
                    captured1 ??= ctx;
                }
                else if (ReferenceEquals(ctx.Model, model2))
                {
                    captured2 ??= ctx;
                }
            }));

        Assert.NotNull(captured1);
        Assert.Equal(1, CountTrazosFormHandlers(captured1!));

        cut.Render(p => p
            .Add(x => x.Model, model2));

        Assert.NotNull(captured2);
        Assert.NotSame(captured1, captured2);
        Assert.Equal(0, CountTrazosFormHandlers(captured1!));
        Assert.Equal(1, CountTrazosFormHandlers(captured2!));

        var afterReplace = childRenders;
        cut.InvokeAsync(() => captured1!.NotifyValidationStateChanged());
        Assert.Equal(afterReplace, childRenders);

        cut.InvokeAsync(() => captured2!.NotifyValidationStateChanged());
        Assert.Equal(afterReplace + 1, childRenders);
    }

    [Fact]
    public async Task Detaches_on_dispose_and_ignores_subsequent_validation_notifications()
    {
        var editContext = new EditContext(new ProfileModel());
        var childRenders = 0;

        var cut = Render<TrazosForm>(p => p
            .Add(x => x.EditContext, editContext)
            .Add(x => x.ChildContent, _ => builder =>
            {
                childRenders++;
            }));

        Assert.Equal(1, CountTrazosFormHandlers(editContext));

        var beforeDispose = childRenders;
        cut.Instance.Dispose();

        Assert.Equal(0, CountTrazosFormHandlers(editContext));

        var exception = await Record.ExceptionAsync(() =>
            cut.InvokeAsync(() => editContext.NotifyValidationStateChanged()));
        Assert.Null(exception);
        Assert.Equal(beforeDispose, childRenders);
    }
}
