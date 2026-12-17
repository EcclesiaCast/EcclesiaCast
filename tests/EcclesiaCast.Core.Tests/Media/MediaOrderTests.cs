using EcclesiaCast.Core.Media;
using EcclesiaCast.Core.Tests.Persistence;
using EcclesiaCast.Data.Persistence;

namespace EcclesiaCast.Core.Tests.Media;

/// <summary>Tanda S de la 1.6.1: the cards of a tab are dragged into the order the carousel follows.</summary>
public class MediaOrderTests
{
    private static readonly int[] Tab = [10, 20, 30, 40];

    [Fact]
    public void A_card_dropped_before_the_first_goes_first()
    {
        Assert.Equal([30, 10, 20, 40], MediaOrder.Move(Tab, [30], 0));
    }

    [Fact]
    public void A_card_dropped_after_the_last_goes_last()
    {
        Assert.Equal([20, 30, 40, 10], MediaOrder.Move(Tab, [10], 4));
    }

    [Fact]
    public void The_gap_counts_the_cards_as_they_were_before_the_move()
    {
        // Between 30 and 40: gap 3, with 10 itself still counted before it.
        Assert.Equal([20, 30, 10, 40], MediaOrder.Move(Tab, [10], 3));
    }

    [Fact]
    public void Dropping_a_card_next_to_itself_changes_nothing()
    {
        Assert.Null(MediaOrder.Move(Tab, [20], 1));
        Assert.Null(MediaOrder.Move(Tab, [20], 2));
    }

    [Fact]
    public void Several_picked_cards_move_together_in_their_order()
    {
        Assert.Equal([20, 10, 40, 30], MediaOrder.Move(Tab, [40, 10], 2));
    }

    [Fact]
    public void Cards_of_another_tab_are_ignored()
    {
        Assert.Null(MediaOrder.Move(Tab, [99], 0));
        Assert.Equal([40, 10, 20, 30], MediaOrder.Move(Tab, [99, 40], 0));
    }

    [Fact]
    public void A_gap_out_of_range_is_taken_as_the_nearest_end()
    {
        Assert.Equal([20, 30, 40, 10], MediaOrder.Move(Tab, [10], 99));
        Assert.Equal([40, 10, 20, 30], MediaOrder.Move(Tab, [40], -3));
    }

    [Fact]
    public void A_new_place_is_after_every_other()
    {
        Assert.Equal(1, MediaOrder.Next([]));
        Assert.Equal(1, MediaOrder.Next([new MediaItem(), new MediaItem()]));
        Assert.Equal(8, MediaOrder.Next([new MediaItem { SortOrder = 7 }, new MediaItem { SortOrder = 2 }]));
    }

    [Fact]
    public void The_library_comes_back_in_the_saved_order()
    {
        using var database = new TempDatabase();
        var repository = new MediaRepository(database.Path);
        var a = repository.Add(new MediaItem { Name = "A", Path = "C:/x/a.jpg", Category = "Carrusel" });
        var b = repository.Add(new MediaItem { Name = "B", Path = "C:/x/b.jpg", Category = "Carrusel" });
        var c = repository.Add(new MediaItem { Name = "C", Path = "C:/x/c.jpg", Category = "Carrusel" });

        // As the bar does after a drag: the tab's cards numbered again.
        var order = MediaOrder.Move([a.Id, b.Id, c.Id], [c.Id], 0)!;
        var all = repository.GetAll();
        for (var i = 0; i < order.Count; i++)
        {
            var item = all.Single(m => m.Id == order[i]);
            item.SortOrder = i + 1;
            repository.Update(item);
        }

        Assert.Equal(["C", "A", "B"], repository.GetAll().Select(m => m.Name));
    }

    [Fact]
    public void A_new_card_goes_to_the_end_even_after_a_reorder()
    {
        using var database = new TempDatabase();
        var repository = new MediaRepository(database.Path);
        var a = repository.Add(new MediaItem { Name = "A", Path = "C:/x/a.jpg", Category = "Carrusel" });
        a.SortOrder = 50;
        repository.Update(a);

        repository.Add(new MediaItem { Name = "Nueva", Path = "C:/x/n.jpg", Category = "Carrusel" });

        Assert.Equal(["A", "Nueva"], repository.GetAll().Select(m => m.Name));
    }
}
