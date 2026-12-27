using System;
using System.Collections.Generic;

public static class ListExtended
{
    public static void Shuffle<T>(this IList<T> list)
    {
        Random rnd = new System.Random();
        
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = rnd.Next(n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }
    
    public static T RandomElement<T>(this IList<T> list)
    {
        if (list == null)
            throw new ArgumentNullException(nameof(list));

        if (list.Count == 0)
            throw new InvalidOperationException("Cannot select a random element from an empty list.");

        return list[UnityEngine.Random.Range(0, list.Count)];
    }
    
    public static T RandomElementExcludingIndex<T>(this IList<T> list, int excludeIndex)
    {
        if (list == null)
            throw new ArgumentNullException(nameof(list));
        
        if (list.Count == 0 || (list.Count == 1 && excludeIndex == 0))
            throw new InvalidOperationException("No valid elements available to select.");

        if (excludeIndex < 0 || excludeIndex >= list.Count)
            return list[UnityEngine.Random.Range(0, list.Count)];

        int roll = UnityEngine.Random.Range(0, list.Count - 1);
        int targetIndex = roll >= excludeIndex ? roll + 1 : roll;
        return list[targetIndex];
    }
}
