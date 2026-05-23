using HelpDesk.Results.Results;
using Microsoft.AspNetCore.Http;

namespace HelpDesk.Results.Extensions;

public static class HtmlResultExtensions
{
    public static IResult Html(this IResultExtensions extensions, string html)
        => new HtmlResult(html);
}