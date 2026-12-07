namespace Coldwire.Rtf2Html.Internal;

/// <summary>
/// Valide les URI selon leur contexte de lien ou d'image.
/// </summary>
internal static class HtmlUriValidator
{
    internal static bool TryValidate(HtmlUri uri, out string? normalizedValue)
    {
        normalizedValue = null;
        if (uri is null)
        {
            return false;
        }

        var value = uri.Value;
        if (string.IsNullOrEmpty(value) ||
            value.StartsWith("//", StringComparison.Ordinal) ||
            value.StartsWith("\\", StringComparison.Ordinal) ||
            value.IndexOf('\\') >= 0)
        {
            return false;
        }

        foreach (var character in value)
        {
            if (char.IsControl(character) ||
                char.IsWhiteSpace(character))
            {
                return false;
            }
        }

        if (value.IndexOf(':') < 0)
        {
            normalizedValue = value;
            return true;
        }

        if (Uri.TryCreate(value, UriKind.Absolute, out var absoluteUri))
        {
            var scheme = absoluteUri.Scheme;
            if (string.Equals(scheme, "http", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(scheme, "https", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrEmpty(absoluteUri.Host))
                {
                    return false;
                }

                normalizedValue = value;
                return true;
            }

            if (string.Equals(scheme, "mailto", StringComparison.OrdinalIgnoreCase) &&
                uri.Context == HtmlUriContext.Link &&
                value.IndexOf('?') < 0 &&
                value.IndexOf('&') < 0 &&
                value.IndexOf('#') < 0)
            {
                var recipient = value.Substring(value.IndexOf(':') + 1);
                var atIndex = recipient.IndexOf('@');
                if (atIndex > 0 &&
                    atIndex == recipient.LastIndexOf('@') &&
                    atIndex < recipient.Length - 1 &&
                    recipient.IndexOf('/') < 0 &&
                    recipient.IndexOf(':') < 0 &&
                    recipient.StartsWith("//", StringComparison.Ordinal) == false)
                {
                    normalizedValue = value;
                    return true;
                }

                return false;
            }

            return false;
        }

        return false;
    }
}
