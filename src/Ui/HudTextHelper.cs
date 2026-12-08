using System;
using System.Collections.Generic;
using System.Text;

namespace HallownestWayfinder
{
    public sealed class HudSymbols
    {
        public string Bullet { get; set; } = "•";
        public string Arrow { get; set; } = "→";
        public string Diamond { get; set; } = "◇";
        public string EmDash { get; set; } = "—";
    }

    public static class HudTextHelper
    {
        public const string ChineseProbeText = "空洞骑士导航路线目标任务完成进度";

        private const string NoLineStartCharacters = "，。、：；！？）】》」』·•—.,:;!?)]}%";

        public static readonly string[] PreferredOsChineseFonts =
        {
            "Microsoft YaHei UI",
            "Microsoft YaHei",
            "DengXian",
            "SimHei",
            "Noto Sans CJK SC",
            "Source Han Sans SC",
            "SimSun",
            "Arial Unicode MS"
        };

        public static readonly string[] SymbolFallbackFonts =
        {
            "Segoe UI Symbol",
            "Arial"
        };

        public static bool ContainsCjk(string? text)
        {
            if (string.IsNullOrEmpty(text)) return false;

            foreach (char ch in text!)
            {
                if (IsCjkCharacter(ch)) return true;
            }
            return false;
        }

        public static bool IsCjkCharacter(char ch) =>
            (ch >= '\u4E00' && ch <= '\u9FFF') ||
            (ch >= '\u3400' && ch <= '\u4DBF') ||
            (ch >= '\u3000' && ch <= '\u303F') ||
            (ch >= '\uFF00' && ch <= '\uFFEF');

        public static bool IsLikelyChineseFontName(string? fontName)
        {
            if (string.IsNullOrEmpty(fontName)) return false;

            string lower = fontName!.ToLowerInvariant();
            return lower.Contains("cjk") ||
                lower.Contains("sc") ||
                lower.Contains("zh") ||
                lower.Contains("chinese") ||
                lower.Contains("noto") ||
                lower.Contains("sourcehan") ||
                lower.Contains("yahei") ||
                lower.Contains("msyh") ||
                lower.Contains("simhei") ||
                lower.Contains("simsun") ||
                lower.Contains("deng") ||
                lower.Contains("pingfang") ||
                lower.Contains("droid");
        }

        public static HudSymbols ResolveSymbols(Func<char, bool>? hasChar)
        {
            return new HudSymbols
            {
                Bullet = PickSymbol(hasChar, "•", "·", "|"),
                Arrow = PickSymbol(hasChar, "→", ">"),
                Diamond = PickSymbol(hasChar, "◇", "◆", "*"),
                EmDash = PickSymbol(hasChar, "—", "-")
            };
        }

        public static float GetBackgroundAlpha(int opacityMode) =>
            opacityMode == 1
                ? 0.20f
                : opacityMode == 2
                    ? 0.00f
                    : opacityMode == 3
                        ? 0.92f
                        : 0.45f;

        public static float GetTextShadowAlpha(float backgroundAlpha) =>
            backgroundAlpha <= 0.25f
                ? 0.88f
                : backgroundAlpha < 0.80f
                    ? 0.65f
                    : 0.00f;

        public static int NextToggledChecklistMode(int currentMode, ref int lastExpandedMode)
        {
            if (currentMode == 0 || currentMode == 1)
            {
                lastExpandedMode = currentMode;
                return 2;
            }

            return lastExpandedMode == 1 ? 1 : 0;
        }

        public static int NextToggledRouteIndex(IReadOnlyList<string> routeIds, int currentIndex)
        {
            if (routeIds == null || routeIds.Count == 0) return currentIndex;

            int completionIndex = -1;
            int casualIndex = -1;
            for (int index = 0; index < routeIds.Count; index++)
            {
                if (string.Equals(routeIds[index], "completion_112", StringComparison.Ordinal))
                    completionIndex = index;
                else if (string.Equals(routeIds[index], "main_story_casual", StringComparison.Ordinal))
                    casualIndex = index;
            }

            if (currentIndex == completionIndex && casualIndex >= 0) return casualIndex;
            if (completionIndex >= 0) return completionIndex;
            return currentIndex;
        }

        public static bool ShouldAutoAdvanceStep(string currentStepKey, bool isStepComplete,
            ref string? manualBacktrackStepKey)
        {
            if (string.Equals(manualBacktrackStepKey, currentStepKey, StringComparison.Ordinal))
            {
                if (!isStepComplete)
                {
                    manualBacktrackStepKey = null;
                }
                return false;
            }

            return isStepComplete;
        }

        public static string WrapText(string? text, float maxWidth, Func<string, float> measureWidth)
        {
            if (string.IsNullOrEmpty(text) || maxWidth <= 0f || measureWidth == null)
                return text ?? string.Empty;

            string normalized = text!.Replace("\r\n", "\n").Replace('\r', '\n');
            string[] paragraphs = normalized.Split('\n');
            StringBuilder result = new StringBuilder(normalized.Length + 16);

            for (int p = 0; p < paragraphs.Length; p++)
            {
                if (p > 0) result.Append('\n');
                string paragraph = paragraphs[p];
                if (paragraph.Length == 0 || measureWidth(paragraph) <= maxWidth)
                {
                    result.Append(paragraph);
                    continue;
                }

                WrapParagraph(paragraph, maxWidth, measureWidth, result);
            }

            return result.ToString();
        }

        private static string PickSymbol(Func<char, bool>? hasChar, params string[] candidates)
        {
            if (hasChar == null) return candidates[0];

            foreach (string candidate in candidates)
            {
                if (candidate.Length > 0 && hasChar(candidate[0]))
                    return candidate;
            }
            return candidates[candidates.Length - 1];
        }

        private static void WrapParagraph(string paragraph, float maxWidth,
            Func<string, float> measureWidth, StringBuilder output)
        {
            List<string> tokens = Tokenize(paragraph);
            StringBuilder currentLine = new StringBuilder();
            bool hasLine = false;

            for (int i = 0; i < tokens.Count; i++)
            {
                string token = tokens[i];
                if (currentLine.Length == 0 && IsWhitespaceToken(token))
                    continue;

                string candidate = currentLine.ToString() + token;
                if (currentLine.Length == 0 || measureWidth(candidate) <= maxWidth)
                {
                    if (currentLine.Length == 0 && token.Length > 1 &&
                        measureWidth(token) > maxWidth)
                    {
                        AppendBrokenToken(token, maxWidth, measureWidth, ref hasLine, currentLine, output);
                    }
                    else
                    {
                        currentLine.Append(token);
                    }
                    continue;
                }

                if (token.Length == 1 && IsNoLineStartCharacter(token[0]) && currentLine.Length > 1)
                {
                    int lastIndex = currentLine.Length - 1;
                    char carriedChar = currentLine[lastIndex];
                    if (!char.IsWhiteSpace(carriedChar) && !IsNoLineStartCharacter(carriedChar))
                    {
                        currentLine.Remove(lastIndex, 1);
                        FlushLine(ref hasLine, currentLine, output);
                        currentLine.Append(carriedChar);
                        currentLine.Append(token);
                        continue;
                    }
                }

                FlushLine(ref hasLine, currentLine, output);

                if (IsWhitespaceToken(token))
                    continue;

                if (token.Length > 1 && measureWidth(token) > maxWidth)
                {
                    AppendBrokenToken(token, maxWidth, measureWidth, ref hasLine, currentLine, output);
                }
                else
                {
                    currentLine.Append(token);
                }
            }

            if (currentLine.Length > 0)
            {
                FlushLine(ref hasLine, currentLine, output);
            }
        }

        private static void AppendBrokenToken(string token, float maxWidth,
            Func<string, float> measureWidth, ref bool hasLine, StringBuilder currentLine,
            StringBuilder output)
        {
            for (int i = 0; i < token.Length; i++)
            {
                char ch = token[i];
                string candidate = currentLine.ToString() + ch;
                if (currentLine.Length > 0 && measureWidth(candidate) > maxWidth)
                {
                    FlushLine(ref hasLine, currentLine, output);
                }
                currentLine.Append(ch);
            }
        }

        private static void FlushLine(ref bool hasLine, StringBuilder currentLine, StringBuilder output)
        {
            if (hasLine) output.Append('\n');
            output.Append(currentLine.ToString().TrimEnd());
            currentLine.Clear();
            hasLine = true;
        }

        private static List<string> Tokenize(string text)
        {
            List<string> tokens = new List<string>();
            int index = 0;
            while (index < text.Length)
            {
                char ch = text[index];
                if (char.IsWhiteSpace(ch))
                {
                    int start = index;
                    while (index < text.Length && char.IsWhiteSpace(text[index])) index++;
                    tokens.Add(text.Substring(start, index - start));
                    continue;
                }

                if (IsAsciiWordChar(ch))
                {
                    int start = index;
                    while (index < text.Length && IsAsciiWordChar(text[index])) index++;
                    tokens.Add(text.Substring(start, index - start));
                    continue;
                }

                tokens.Add(ch.ToString());
                index++;
            }
            return tokens;
        }

        private static bool IsAsciiWordChar(char ch) =>
            (ch >= 'a' && ch <= 'z') ||
            (ch >= 'A' && ch <= 'Z') ||
            (ch >= '0' && ch <= '9') ||
            ch == '_' || ch == '-' || ch == '/' || ch == '%' || ch == '+';

        private static bool IsWhitespaceToken(string token) =>
            token.Length > 0 && char.IsWhiteSpace(token[0]);

        private static bool IsNoLineStartCharacter(char ch) =>
            NoLineStartCharacters.IndexOf(ch) >= 0;
    }
}
