namespace Manager.UI.ImGuiHelpers
{
    /// <summary>
    /// The ImGuiIV text functions run String.Format on their text even without arguments, and most of them then hand the result
    /// to ImGui as a printf format. Arbitrary text (log lines, exception messages, file paths, names chosen by scripts) with
    /// '{', '}' or '%' therefore has to be escaped first: unescaped it threw FormatException in the middle of the frame, or
    /// made ImGui read printf arguments that do not exist.
    /// </summary>
    internal static class ImText
    {
        /// <summary>
        /// Escapes <paramref name="text"/> for Text, TextDisabled, TextWrapped, TextColored, BulletText, SetTooltip, SetItemTooltip
        /// and popup descriptions (String.Format, then printf).
        /// </summary>
        public static string ForFormatted(string text)
        {
            return ForUnformatted(text)?.Replace("%", "%%");
        }
        /// <summary>Escapes <paramref name="text"/> for TextUnformatted (String.Format only; ImGui prints it as is).</summary>
        public static string ForUnformatted(string text)
        {
            return text?.Replace("{", "{{").Replace("}", "}}");
        }
    }
}
