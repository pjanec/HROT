using Xunit;

namespace Hrot.Presentation.Tests.Orders;

/// <summary>⭐ CE-6592 (walking T29) — the task picker's preview shows a nested params value by its fields, not by its type name.</summary>
public sealed class TaskPreviewFormatTests
{
    public struct Post { public float SearchRadius; public bool Hold; }

    [Fact]
    public void CE6592_ANestedParamsStruct_ReadsByItsFields()
        => Assert.Equal("search radius 2.5, hold yes", Hrot.Presentation.Orders.TaskPicker.Format(new Post { SearchRadius = 2.5f, Hold = true }));
}
