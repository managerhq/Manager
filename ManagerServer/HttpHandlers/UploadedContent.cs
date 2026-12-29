using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;

namespace ManagerServer.HttpHandlers
{
    // Response headers for content that users uploaded (attachments, images, logos).
    // Such content is served from the application's own origin, so it must never be
    // able to run script there: a script in an uploaded file would act with the
    // session of whoever opens it.
    internal static class UploadedContent
    {
        private const string Sandbox = "sandbox";
        private const string Binary = "application/octet-stream";
        private const string Pdf = "application/pdf";

        private static readonly FileExtensionContentTypeProvider ContentTypes = new();

        // Types the browser may display in place. Everything else is downloaded.
        private static readonly HashSet<string> InlineTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            Pdf,
            "image/png",
            "image/jpeg",
            "image/gif",
            "image/webp",
            "image/bmp",
            "text/plain",
        };

        internal static void SetAttachmentHeaders(HttpResponse response, string fileName)
        {
            fileName ??= string.Empty;
            if (!ContentTypes.TryGetContentType(fileName, out var contentType)) contentType = Binary;

            var inline = InlineTypes.Contains(contentType);

            response.ContentType = contentType;
            response.Headers["X-Content-Type-Options"] = "nosniff";
            response.Headers["Content-Disposition"] = (inline ? "inline" : "attachment") + "; filename*=UTF-8''" + Uri.EscapeDataString(fileName);

            // The browser's built-in PDF viewer does not work in a sandboxed document,
            // and a PDF cannot run script on this origin.
            if (!string.Equals(contentType, Pdf, StringComparison.OrdinalIgnoreCase))
            {
                response.Headers["Content-Security-Policy"] = Sandbox;
            }
        }

        // The stored content type comes from the uploader. The sandbox policy does not
        // affect <img>, and it stops script (for example in SVG) when the URL is opened directly.
        internal static void SetImageHeaders(HttpResponse response, string storedContentType)
        {
            response.ContentType = ImageContentType(storedContentType);
            response.Headers["X-Content-Type-Options"] = "nosniff";
            response.Headers["Content-Security-Policy"] = Sandbox;
        }

        internal static IResult ImageResult(byte[] content, string storedContentType) => new ImageFileResult(content, storedContentType);

        private static string ImageContentType(string storedContentType)
        {
            if (string.IsNullOrWhiteSpace(storedContentType)) return Binary;

            var mediaType = storedContentType.Split(';')[0].Trim();
            if (!mediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)) return Binary;

            foreach (var c in mediaType)
            {
                if (!(char.IsAsciiLetterOrDigit(c) || c == '/' || c == '+' || c == '-' || c == '.')) return Binary;
            }

            return mediaType;
        }

        private sealed class ImageFileResult(byte[] content, string storedContentType) : IResult
        {
            public Task ExecuteAsync(HttpContext httpContext)
            {
                httpContext.Response.Headers["X-Content-Type-Options"] = "nosniff";
                httpContext.Response.Headers["Content-Security-Policy"] = Sandbox;
                return Results.File(content, contentType: ImageContentType(storedContentType)).ExecuteAsync(httpContext);
            }
        }
    }
}
