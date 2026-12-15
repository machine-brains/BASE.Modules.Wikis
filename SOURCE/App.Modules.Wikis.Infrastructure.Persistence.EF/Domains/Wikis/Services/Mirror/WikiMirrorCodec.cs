using System.Globalization;
using System.Text;
using YamlDotNet.Serialization;

namespace App.Modules.Wikis.Infrastructure.Domains.Wikis.Services.Mirror
{
    /// <summary>
    /// Writes and reads the text of a system wiki's files: <c>#wiki:</c> header comments, then YAML.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: the file shape of ADR-044 section 2.4, the same idea as the VDL files: catalogue facts in header
    /// comments (stripped before the body is read), the content in YAML, the page text in a block scalar so a
    /// person can read and diff it.
    /// </para>
    /// <para>
    /// Constellation: <see cref="WikiMirrorWriter"/> writes through <c>Write*</c>; the sweep and the restore read
    /// through <c>TryParse*</c>. Reading uses YamlDotNet; writing is hand-built so the layout is exact and stable.
    /// </para>
    /// <para>
    /// Invariant: the text round-trips exactly. The writer prefers a literal block (<c>|2-</c>) but proves it by
    /// reading it back; any text it cannot reproduce (a trailing newline, control characters, unusual separators) is
    /// written as a double-quoted scalar instead, which always can. Line endings are normalised to LF before
    /// writing, and the content hash is over that normalised text, so the database and the file agree.
    /// </para>
    /// </remarks>
    public static class WikiMirrorCodec
    {
        private const string HeaderPrefix = "#wiki:";

        private static readonly IDeserializer Reader = new DeserializerBuilder().Build();

        /// <summary>Writes a page's <c>current.yaml</c> or <c>draft.yaml</c>.</summary>
        /// <param name="document">The page or draft.</param>
        public static string WritePage(WikiMirrorPageDocument document)
        {
            ArgumentNullException.ThrowIfNull(document);

            StringBuilder builder = new StringBuilder();
            Header(builder, "id", document.Id.ToString("D"));
            Header(builder, "wiki", document.WikiId.ToString("D"));
            Header(builder, "path", document.Path);
            Header(builder, "state", document.State);
            if (document.ReleasedOnUtc.HasValue)
            {
                Header(builder, "released", document.ReleasedOnUtc.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
            }

            if (document.DraftId.HasValue)
            {
                Header(builder, "draft", document.DraftId.Value.ToString("D"));
                Header(builder, "based-on", document.BasedOnContentHash);
            }

            builder.Append("format: ").Append(Scalar(document.Format)).Append('\n');
            builder.Append("title: ").Append(Scalar(document.Title)).Append('\n');
            builder.Append("description: ").Append(Scalar(document.Description)).Append('\n');
            AppendBody(builder, document.Body);
            return builder.ToString();
        }

        /// <summary>Reads a page's <c>current.yaml</c> or <c>draft.yaml</c>.</summary>
        /// <param name="text">The file text.</param>
        /// <param name="document">The page when it reads.</param>
        /// <param name="error">Why it does not read.</param>
        public static bool TryParsePage(string text, out WikiMirrorPageDocument document, out string error)
        {
            document = new WikiMirrorPageDocument();
            if (!TrySplit(text, out Dictionary<string, string> header, out Dictionary<string, object> yaml, out error))
            {
                return false;
            }

            if (!TryGuid(header, "id", out Guid id)
                || !TryGuid(header, "wiki", out Guid wikiId)
                || !header.TryGetValue("path", out string? path)
                || !header.TryGetValue("state", out string? state))
            {
                error = "A required header (id, wiki, path or state) is missing or invalid.";
                return false;
            }

            Guid? draftId = null;
            if (header.ContainsKey("draft"))
            {
                if (!TryGuid(header, "draft", out Guid parsedDraft))
                {
                    error = "The draft header is not a GUID.";
                    return false;
                }

                draftId = parsedDraft;
            }

            DateTime? released = null;
            if (header.TryGetValue("released", out string? releasedText))
            {
                if (!DateTime.TryParse(releasedText, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsedDate))
                {
                    error = "The released header is not a date.";
                    return false;
                }

                released = parsedDate;
            }

            document = new WikiMirrorPageDocument
            {
                Id = id,
                WikiId = wikiId,
                Path = path,
                State = state,
                ReleasedOnUtc = released,
                DraftId = draftId,
                BasedOnContentHash = header.GetValueOrDefault("based-on") ?? string.Empty,
                Format = Text(yaml, "format"),
                Title = Text(yaml, "title"),
                Description = Text(yaml, "description"),
                Body = Text(yaml, "body"),
            };
            return true;
        }

        /// <summary>Writes a wiki's <c>wiki.yaml</c>.</summary>
        /// <param name="document">The wiki.</param>
        public static string WriteWiki(WikiMirrorWikiDocument document)
        {
            ArgumentNullException.ThrowIfNull(document);

            StringBuilder builder = new StringBuilder();
            Header(builder, "id", document.Id.ToString("D"));
            Header(builder, "kind", document.SubjectKind);
            Header(builder, "subject", document.SubjectId.ToString("D"));
            Header(builder, "key", document.Key);
            Header(builder, "culture", document.CultureCode);
            builder.Append("title: ").Append(Scalar(document.Title)).Append('\n');
            builder.Append("description: ").Append(Scalar(document.Description)).Append('\n');
            builder.Append("enabled: ").Append(document.Enabled ? "true" : "false").Append('\n');
            builder.Append("releaseMode: ").Append(Scalar(document.ReleaseMode)).Append('\n');
            builder.Append("requiresReview: ").Append(document.RequiresReview ? "true" : "false").Append('\n');
            if (document.Grants.Count == 0)
            {
                builder.Append("grants: []\n");
            }
            else
            {
                builder.Append("grants:\n");
                foreach (WikiMirrorGrant grant in document.Grants.OrderBy(g => g.Id))
                {
                    builder.Append("  - id: ").Append(Scalar(grant.Id.ToString("D"))).Append('\n');
                    builder.Append("    permission: ").Append(Scalar(grant.PermissionKey)).Append('\n');
                    builder.Append("    principalType: ").Append(grant.PrincipalType.ToString(CultureInfo.InvariantCulture)).Append('\n');
                    builder.Append("    principalId: ").Append(Scalar(grant.PrincipalId.ToString("D"))).Append('\n');
                    if (grant.PathPrefix is not null)
                    {
                        builder.Append("    pathPrefix: ").Append(Scalar(grant.PathPrefix)).Append('\n');
                    }

                    if (grant.PageId.HasValue)
                    {
                        builder.Append("    pageId: ").Append(Scalar(grant.PageId.Value.ToString("D"))).Append('\n');
                    }
                }
            }

            return builder.ToString();
        }

        /// <summary>Reads a wiki's <c>wiki.yaml</c>.</summary>
        /// <param name="text">The file text.</param>
        /// <param name="document">The wiki when it reads.</param>
        /// <param name="error">Why it does not read.</param>
        public static bool TryParseWiki(string text, out WikiMirrorWikiDocument document, out string error)
        {
            document = new WikiMirrorWikiDocument();
            if (!TrySplit(text, out Dictionary<string, string> header, out Dictionary<string, object> yaml, out error))
            {
                return false;
            }

            if (!TryGuid(header, "id", out Guid id)
                || !TryGuid(header, "subject", out Guid subjectId)
                || !header.TryGetValue("kind", out string? kind)
                || !header.TryGetValue("key", out string? key)
                || !header.TryGetValue("culture", out string? culture))
            {
                error = "A required header (id, kind, subject, key or culture) is missing or invalid.";
                return false;
            }

            List<WikiMirrorGrant> grants = new List<WikiMirrorGrant>();
            if (yaml.TryGetValue("grants", out object? grantsNode) && grantsNode is List<object> items)
            {
                foreach (object item in items)
                {
                    if (item is not Dictionary<object, object> map)
                    {
                        error = "A grant is not a mapping.";
                        return false;
                    }

                    Dictionary<string, object> fields = map.ToDictionary(p => Convert.ToString(p.Key, CultureInfo.InvariantCulture) ?? string.Empty, p => p.Value);
                    if (!Guid.TryParse(Text(fields, "id"), out Guid grantId)
                        || !Guid.TryParse(Text(fields, "principalId"), out Guid principalId)
                        || !int.TryParse(Text(fields, "principalType"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int principalType))
                    {
                        error = "A grant has an invalid id, principalId or principalType.";
                        return false;
                    }

                    grants.Add(new WikiMirrorGrant
                    {
                        Id = grantId,
                        PermissionKey = Text(fields, "permission"),
                        PrincipalType = principalType,
                        PrincipalId = principalId,
                        PathPrefix = fields.ContainsKey("pathPrefix") ? Text(fields, "pathPrefix") : null,
                        PageId = Guid.TryParse(Text(fields, "pageId"), out Guid pageId) ? pageId : null,
                    });
                }
            }

            document = new WikiMirrorWikiDocument
            {
                Id = id,
                SubjectKind = kind,
                SubjectId = subjectId,
                Key = key,
                CultureCode = culture,
                Title = Text(yaml, "title"),
                Description = Text(yaml, "description"),
                Enabled = string.Equals(Text(yaml, "enabled"), "true", StringComparison.OrdinalIgnoreCase),
                ReleaseMode = Text(yaml, "releaseMode"),
                RequiresReview = string.Equals(Text(yaml, "requiresReview"), "true", StringComparison.OrdinalIgnoreCase),
                Grants = grants,
            };
            return true;
        }

        /// <summary>Writes a media item's sidecar.</summary>
        /// <param name="document">The media item.</param>
        public static string WriteMedia(WikiMirrorMediaDocument document)
        {
            ArgumentNullException.ThrowIfNull(document);

            StringBuilder builder = new StringBuilder();
            builder.Append("id: ").Append(Scalar(document.Id.ToString("D"))).Append('\n');
            builder.Append("mediaType: ").Append(Scalar(document.MediaType)).Append('\n');
            builder.Append("contentHash: ").Append(Scalar(document.ContentHash)).Append('\n');
            builder.Append("title: ").Append(Scalar(document.Title)).Append('\n');
            builder.Append("description: ").Append(Scalar(document.Description)).Append('\n');
            if (document.SourceMediaId.HasValue)
            {
                builder.Append("sourceMediaId: ").Append(Scalar(document.SourceMediaId.Value.ToString("D"))).Append('\n');
            }

            return builder.ToString();
        }

        /// <summary>Reads a media item's sidecar.</summary>
        /// <param name="text">The file text.</param>
        /// <param name="document">The media item when it reads.</param>
        /// <param name="error">Why it does not read.</param>
        public static bool TryParseMedia(string text, out WikiMirrorMediaDocument document, out string error)
        {
            document = new WikiMirrorMediaDocument();
            if (!TrySplit(text, out _, out Dictionary<string, object> yaml, out error))
            {
                return false;
            }

            if (!Guid.TryParse(Text(yaml, "id"), out Guid id))
            {
                error = "The media id is missing or invalid.";
                return false;
            }

            document = new WikiMirrorMediaDocument
            {
                Id = id,
                MediaType = Text(yaml, "mediaType"),
                ContentHash = Text(yaml, "contentHash"),
                Title = Text(yaml, "title"),
                Description = Text(yaml, "description"),
                SourceMediaId = Guid.TryParse(Text(yaml, "sourceMediaId"), out Guid source) ? source : null,
            };
            return true;
        }

        private static void Header(StringBuilder builder, string name, string value)
        {
            builder.Append(HeaderPrefix).Append(name).Append('=').Append((value ?? string.Empty).Replace('\n', ' ').Replace('\r', ' ')).Append('\n');
        }

        /// <summary>Writes a single-line scalar: single-quoted, or double-quoted when it holds control characters.</summary>
        private static string Scalar(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "''";
            }

            return value.Any(NeedsEscaping) ? DoubleQuoted(value) : "'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";
        }

        private static bool NeedsEscaping(char c)
        {
            return (c < 0x20 && c != '\t') || c == 0x7F || c == '\u0085' || c == '\u2028' || c == '\u2029' || c == '\uFEFF';
        }

        private static string DoubleQuoted(string value)
        {
            StringBuilder builder = new StringBuilder("\"");
            foreach (char c in value)
            {
                switch (c)
                {
                    case '\\': builder.Append("\\\\"); break;
                    case '"': builder.Append("\\\""); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default:
                        if (NeedsEscaping(c))
                        {
                            builder.Append("\\u").Append(((int)c).ToString("X4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }

                        break;
                }
            }

            return builder.Append('"').ToString();
        }

        /// <summary>
        /// Writes the body as a literal block when that reads back exactly, otherwise as a double-quoted scalar.
        /// </summary>
        private static void AppendBody(StringBuilder builder, string? body)
        {
            string text = body ?? string.Empty;
            if (text.Length == 0)
            {
                builder.Append("body: ''\n");
                return;
            }

            string literal = TryLiteral(text);
            if (literal.Length > 0 && ReadsBack(literal, text))
            {
                builder.Append(literal);
                return;
            }

            builder.Append("body: ").Append(DoubleQuoted(text)).Append('\n');
        }

        private static string TryLiteral(string text)
        {
            if (text.EndsWith('\n') || text.Contains('\r') || text.Any(c => NeedsEscaping(c) && c != '\n'))
            {
                return string.Empty;
            }

            StringBuilder builder = new StringBuilder("body: |2-\n");
            foreach (string line in text.Split('\n'))
            {
                if (line.Length > 0)
                {
                    builder.Append("  ").Append(line);
                }

                builder.Append('\n');
            }

            return builder.ToString();
        }

        private static bool ReadsBack(string candidate, string expected)
        {
            try
            {
                Dictionary<string, object> parsed = Reader.Deserialize<Dictionary<string, object>>(candidate);
                return parsed.TryGetValue("body", out object? value) && string.Equals(value as string, expected, StringComparison.Ordinal);
            }
            catch (YamlDotNet.Core.YamlException)
            {
                return false;
            }
        }

        private static bool TrySplit(
            string text,
            out Dictionary<string, string> header,
            out Dictionary<string, object> yaml,
            out string error)
        {
            header = new Dictionary<string, string>(StringComparer.Ordinal);
            yaml = new Dictionary<string, object>(StringComparer.Ordinal);
            error = string.Empty;

            if (text is null)
            {
                error = "The file is empty.";
                return false;
            }

            StringBuilder body = new StringBuilder();
            foreach (string line in text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
            {
                if (line.StartsWith(HeaderPrefix, StringComparison.Ordinal))
                {
                    int equals = line.IndexOf('=', StringComparison.Ordinal);
                    if (equals > HeaderPrefix.Length)
                    {
                        header[line[HeaderPrefix.Length..equals]] = line[(equals + 1)..];
                    }
                }
                else
                {
                    body.Append(line).Append('\n');
                }
            }

            try
            {
                Dictionary<string, object>? parsed = Reader.Deserialize<Dictionary<string, object>>(body.ToString());
                yaml = parsed ?? new Dictionary<string, object>(StringComparer.Ordinal);
                return true;
            }
            catch (YamlDotNet.Core.YamlException exception)
            {
                error = "The YAML could not be read: " + exception.Message;
                return false;
            }
        }

        private static bool TryGuid(Dictionary<string, string> header, string name, out Guid value)
        {
            value = Guid.Empty;
            return header.TryGetValue(name, out string? text) && Guid.TryParse(text, out value) && value != Guid.Empty;
        }

        private static string Text(Dictionary<string, object> map, string key)
        {
            return map.TryGetValue(key, out object? value) ? Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty : string.Empty;
        }
    }
}
