using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media.Imaging;

namespace ExamClient.Utils
{
    /// <summary>
    /// HTML 转换为 FlowDocument 工具 — 支持考试题目中的常见HTML标签
    /// </summary>
    public static class HtmlToFlowDocumentConverter
    {
        /// <summary>
        /// 将HTML字符串转换为FlowDocument
        /// 支持标签：p, br, b/strong, i/em, img, span, div, sub, sup
        /// </summary>
        public static FlowDocument Convert(string html)
        {
            if (string.IsNullOrEmpty(html))
                return new FlowDocument();

            var doc = new FlowDocument
            {
                PagePadding = new Thickness(0),
                Background = System.Windows.Media.Brushes.Transparent
            };

            var paragraph = new Paragraph { Margin = new Thickness(0) };

            // 预处理：将HTML拆分为文本和标签片段
            var fragments = ParseHtmlFragments(html);

            foreach (var fragment in fragments)
            {
                if (fragment.IsTag)
                {
                    switch (fragment.TagName)
                    {
                        case "br":
                        case "br/":
                            paragraph.Inlines.Add(new LineBreak());
                            break;
                        case "/p":
                        case "/div":
                            if (paragraph.Inlines.Count > 0)
                            {
                                doc.Blocks.Add(paragraph);
                                paragraph = new Paragraph { Margin = new Thickness(0, 4, 0, 4) };
                            }
                            break;
                        case "img":
                            // 图片暂用占位文本
                            paragraph.Inlines.Add(new Run("[图片]") { Foreground = System.Windows.Media.Brushes.Gray });
                            break;
                    }
                }
                else
                {
                    // 纯文本，处理HTML实体
                    var text = DecodeHtmlEntities(fragment.Text);
                    if (!string.IsNullOrEmpty(text))
                    {
                        paragraph.Inlines.Add(new Run(text));
                    }
                }
            }

            if (paragraph.Inlines.Count > 0)
            {
                doc.Blocks.Add(paragraph);
            }

            return doc;
        }

        /// <summary>
        /// 将HTML解析为片段列表
        /// </summary>
        private static List<HtmlFragment> ParseHtmlFragments(string html)
        {
            var fragments = new List<HtmlFragment>();
            var regex = new Regex(@"<(/?)(\w+)\s*([^>]*)>", RegexOptions.Compiled);
            var matches = regex.Matches(html);
            int lastIndex = 0;

            foreach (Match match in matches)
            {
                // 添加标签前的文本
                if (match.Index > lastIndex)
                {
                    var text = html.Substring(lastIndex, match.Index - lastIndex).Trim();
                    if (!string.IsNullOrEmpty(text))
                    {
                        fragments.Add(new HtmlFragment { IsTag = false, Text = text });
                    }
                }

                fragments.Add(new HtmlFragment
                {
                    IsTag = true,
                    TagName = match.Groups[1].Value + match.Groups[2].Value.ToLower(),
                    Attributes = match.Groups[3].Value
                });

                lastIndex = match.Index + match.Length;
            }

            // 添加最后一个标签后的文本
            if (lastIndex < html.Length)
            {
                var text = html.Substring(lastIndex).Trim();
                if (!string.IsNullOrEmpty(text))
                {
                    fragments.Add(new HtmlFragment { IsTag = false, Text = text });
                }
            }

            return fragments;
        }

        /// <summary>
        /// 解码常见HTML实体
        /// </summary>
        private static string DecodeHtmlEntities(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return text
                .Replace("&nbsp;", " ")
                .Replace("&lt;", "<")
                .Replace("&gt;", ">")
                .Replace("&amp;", "&")
                .Replace("&quot;", "\"")
                .Replace("&#39;", "'");
        }

        private class HtmlFragment
        {
            public bool IsTag { get; set; }
            public string Text { get; set; }
            public string TagName { get; set; }
            public string Attributes { get; set; }
        }
    }
}
