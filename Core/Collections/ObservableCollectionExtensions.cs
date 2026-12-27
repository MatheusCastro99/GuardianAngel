using System.Collections.ObjectModel;

namespace GuardianAngel.Core.Collections
{
    public static class ObservableCollectionExtensions
    {
        //Turns the shown list into the wanted one with single-item changes matched by key, never a Reset, so a list control keeps
        //its scroll position and only redraws what changed. An entry whose instance is the same is left alone (moved if needed);
        //a different instance with the same key, an edit or a conversion, replaces it.
        public static void UpdateByKey<T, TKey>(this ObservableCollection<T> shown, IReadOnlyList<T> wanted, Func<T, TKey> keyOf)
            where T : class
            where TKey : notnull
        {
            HashSet<TKey> wantedKeys = wanted.Select(keyOf).ToHashSet();

            for (int index = shown.Count - 1; index >= 0; index--)
            {
                if (!wantedKeys.Contains(keyOf(shown[index])))
                {
                    shown.RemoveAt(index);
                }
            }

            for (int target = 0; target < wanted.Count; target++)
            {
                int current = IndexOfKey(shown, keyOf(wanted[target]), target, keyOf);

                if (current < 0)
                {
                    shown.Insert(target, wanted[target]);
                    continue;
                }

                if (current != target)
                {
                    shown.Move(current, target);
                }

                if (!ReferenceEquals(shown[target], wanted[target]))
                {
                    shown[target] = wanted[target];
                }
            }

            while (shown.Count > wanted.Count) //Only if a key was listed twice
            {
                shown.RemoveAt(shown.Count - 1);
            }
        }

        //Searches from start: everything before it is already in place
        private static int IndexOfKey<T, TKey>(ObservableCollection<T> shown, TKey key, int start, Func<T, TKey> keyOf)
            where TKey : notnull
        {
            for (int index = start; index < shown.Count; index++)
            {
                if (EqualityComparer<TKey>.Default.Equals(keyOf(shown[index]), key))
                {
                    return index;
                }
            }

            return -1;
        }
    }
}
