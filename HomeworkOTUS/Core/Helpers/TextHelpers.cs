using System.Text;

namespace HomeworkOTUS.Core.Helpers;

public static class TextHelpers {
	public static string ClearMark(string text) {
		ReadOnlySpan<char> specialChars = ['\\', '_', '*', '[', ']', '(', ')', '~', '`', '>', '#', '+', '-', '=', '|', '{', '}', '.', '!'];
		var sb = new StringBuilder(text.Length);

		foreach (var ch in text) {
			if (specialChars.Contains(ch))
				sb.Append('\\');
			sb.Append(ch);
		}

		return sb.ToString();
	}
}
