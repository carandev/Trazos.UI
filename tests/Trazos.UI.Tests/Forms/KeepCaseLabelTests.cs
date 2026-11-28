using Trazos.UI.Components;

namespace Trazos.UI.Tests.Forms;

public class KeepCaseLabelTests : BunitContext
{
    [Fact]
    public void Labels_stay_uppercase_by_default()
    {
        var cut = Render<TextInput>(p => p.Add(x => x.Label, "Nombre"));

        Assert.DoesNotContain("trazos-input-label-keep-case", cut.Find("label").ClassList);
        Assert.Contains("trazos-input-label", cut.Find("label").ClassList);
    }

    [Fact]
    public void KeepCase_keeps_the_label_as_written_in_single_line_fields()
    {
        var cut = Render<TextInput>(p => p.Add(x => x.Label, "Juan Pérez · $ 1.750.905").Add(x => x.KeepCase, true));

        Assert.Contains("trazos-input-label-keep-case", cut.Find("label.trazos-input-label").ClassList);
    }

    [Fact]
    public void KeepCase_works_on_select_and_text_area()
    {
        var select = Render<SelectInput<string>>(p => p.Add(x => x.Label, "Empresa").Add(x => x.KeepCase, true));
        var area = Render<TextArea>(p => p.Add(x => x.Label, "Notas").Add(x => x.KeepCase, true));

        Assert.Contains("trazos-input-label-keep-case", select.Find("label.trazos-input-label").ClassList);
        Assert.Contains("trazos-input-label-keep-case", area.Find("label.trazos-input-label").ClassList);
    }
}
