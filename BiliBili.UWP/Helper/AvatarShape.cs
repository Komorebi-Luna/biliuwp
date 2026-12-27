using Windows.UI.Xaml;
using Windows.UI.Xaml.Shapes;
using System.Collections.Generic;
using System.Linq;

namespace BiliBili.UWP.Helper
{
    public sealed class AvatarShape : DependencyObject
    {
        public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
            "Enabled", typeof(bool), typeof(AvatarShape), new PropertyMetadata(false, Changed));
        public static bool GetEnabled(DependencyObject obj) => (bool)obj.GetValue(EnabledProperty);
        public static void SetEnabled(DependencyObject obj, bool value) => obj.SetValue(EnabledProperty, value);

        [System.ThreadStatic] private static HashSet<Rectangle> visible;
        private static void Changed(DependencyObject obj, DependencyPropertyChangedEventArgs args)
        {
            if (!(obj is Rectangle rect)) return;
            rect.Loaded -= Loaded;
            rect.Unloaded -= Unloaded;
            visible?.Remove(rect);
            if ((bool)args.NewValue)
            {
                rect.Loaded += Loaded;
                rect.Unloaded += Unloaded;
                Apply(rect);
            }
        }
        private static void Loaded(object sender, RoutedEventArgs e)
        {
            var rect = (Rectangle)sender;
            if (visible == null) visible = new HashSet<Rectangle>();
            visible.Add(rect);
            Apply(rect);
        }
        private static void Unloaded(object sender, RoutedEventArgs e) => visible?.Remove((Rectangle)sender);
        private static void Apply(Rectangle rect) => rect.RadiusX = rect.RadiusY = SettingHelper.SquareAvatars ? 0 : 512;
        internal static void Refresh()
        {
            if (visible != null) foreach (var rect in visible.ToArray()) Apply(rect);
        }
    }
}
