using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace EcclesiaCast.Ui.Tests;

/// <summary>
/// How the library list treats the chosen song when it is filled again. The
/// centre panel follows the tabs relying on this (MainViewModel.ShowCenterOfTab):
/// a chosen song that is not listed stays chosen, so the tab code cannot count
/// on the list to let go of it.
/// </summary>
public class LibrarySelectionTests
{
    private sealed class Library
    {
        public ObservableCollection<string> Songs { get; } = ["a song"];

        public string? Selected { get; set; }
    }

    private static void OnSta(Action test)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { test(); }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
            throw failure;
    }

    private static ListBox ListOf(Library library)
    {
        var list = new ListBox { ItemsSource = library.Songs };
        BindingOperations.SetBinding(list, Selector.SelectedItemProperty,
            new Binding(nameof(Library.Selected)) { Source = library, Mode = BindingMode.TwoWay });
        return list;
    }

    [Fact]
    public void Emptying_the_list_lets_go_of_the_listed_song() => OnSta(() =>
    {
        var library = new Library();
        var list = ListOf(library);
        list.SelectedItem = "a song";
        Assert.Equal("a song", library.Selected);

        library.Songs.Clear();

        Assert.Null(library.Selected);
    });

    [Fact]
    public void A_chosen_song_that_is_not_listed_stays_chosen() => OnSta(() =>
    {
        var library = new Library { Selected = "filtered out" };
        ListOf(library);

        library.Songs.Clear();
        library.Songs.Add("a sermon");

        Assert.Equal("filtered out", library.Selected);
    });
}
