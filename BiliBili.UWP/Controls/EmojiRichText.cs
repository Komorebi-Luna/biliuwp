using BiliBili.UWP.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Documents;
using Windows.UI.Xaml.Media.Imaging;

namespace BiliBili.UWP.Controls
{
    /// <summary>Renders dynamic rich text with inline Bilibili emoji images.</summary>
    public sealed class EmojiRichText : UserControl
    {
        readonly RichTextBlock block;
        public static readonly DependencyProperty SegmentsProperty = DependencyProperty.Register(
            "Segments", typeof(object), typeof(EmojiRichText), new PropertyMetadata(null, OnSegmentsChanged));

        public EmojiRichText()
        {
            block = new RichTextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                IsTextSelectionEnabled = true,
                FontSize = 14
            };
            Content = block;
        }

        public object Segments
        {
            get { return GetValue(SegmentsProperty); }
            set { SetValue(SegmentsProperty, value); }
        }

        static void OnSegmentsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((EmojiRichText)d).Rebuild(e.NewValue as IEnumerable<DynamicTextSegment>);
        }

        void Rebuild(IEnumerable<DynamicTextSegment> segments)
        {
            block.Blocks.Clear();
            var paragraph = new Paragraph();
            if (segments != null)
            {
                foreach (var seg in segments)
                {
                    if (seg == null) continue;
                    if (seg.IsEmoji)
                    {
                        try
                        {
                            var image = new Image
                            {
                                Source = new BitmapImage(new Uri(seg.EmojiUrl)),
                                Width = 22,
                                Height = 22,
                                Margin = new Thickness(1, 0, 1, -4)
                            };
                            paragraph.Inlines.Add(new InlineUIContainer { Child = image });
                        }
                        catch (Exception)
                        {
                            paragraph.Inlines.Add(new Run { Text = seg.Text ?? "" });
                        }
                        continue;
                    }
                    AddText(paragraph, seg.Text, seg.JumpUrl);
                }
            }
            block.Blocks.Add(paragraph);
        }

        void AddText(Paragraph paragraph, string text, string jumpUrl)
        {
            if (string.IsNullOrEmpty(text)) return;
            var parts = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            Uri uri = null;
            if (!string.IsNullOrEmpty(jumpUrl) && (jumpUrl.StartsWith("http://") || jumpUrl.StartsWith("https://")))
            {
                Uri.TryCreate(jumpUrl, UriKind.Absolute, out uri);
            }
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0) paragraph.Inlines.Add(new LineBreak());
                if (parts[i].Length == 0) continue;
                if (uri != null)
                {
                    var link = new Hyperlink { NavigateUri = uri };
                    link.Inlines.Add(new Run { Text = parts[i] });
                    paragraph.Inlines.Add(link);
                }
                else
                {
                    paragraph.Inlines.Add(new Run { Text = parts[i] });
                }
            }
        }
    }
}
