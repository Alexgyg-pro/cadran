using System.Collections.ObjectModel;

namespace Cadran.ViewModels;

internal static class CollectionExtensions
{
    public static void ReplaceAvec<T>(this ObservableCollection<T> collection, IEnumerable<T> elements)
    {
        collection.Clear();
        foreach (var element in elements)
        {
            collection.Add(element);
        }
    }
}
