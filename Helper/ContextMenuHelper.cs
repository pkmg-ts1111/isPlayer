using System.Windows;
using System.Windows.Controls;

namespace isPlayer.Helper
{
    public static class ContextMenuHelper
    {
        public static T? GetPlacement<T>(object obj) where T : DependencyObject
        {
            if (obj is not MenuItem m)
                return null;

            if (m.Parent is not ContextMenu c)
                return null;

            return c.PlacementTarget as T;
        }
    }
}
