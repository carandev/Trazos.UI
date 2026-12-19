using System.Collections.Generic;

namespace Trazos.UI.Components;

/// <summary>Consecutive rows of a <see cref="DataTable{TItem}"/> that share the same key.</summary>
/// <param name="Key">The value returned by <c>GroupBy</c> for these rows.</param>
/// <param name="Items">The rows of the group, in their order.</param>
public sealed record DataTableGroup<TItem>(object? Key, IReadOnlyList<TItem> Items);
