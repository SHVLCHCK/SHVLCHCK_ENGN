// 261229_code
// 261229_documentation
namespace Shvlchck.Cli.Manuals;

/// <summary>How the web pages of manuals look, on a phone and a large screen, in daylight and in the dark.</summary>
internal static class ManualLook
{
    /// <summary>
    /// The style sheet. In a book with several pages, only the page with the chosen link shows, or the first one. A browser that does not know
    /// how to do that shows all of them below each other.
    /// </summary>
    public const string Style = """
        :root {
          --paper: #ffffff; --ink: #1d2330; --quiet: #5a6478; --line: #d6dbe5; --shade: #f2f4f8; --link: #0b63b5;
        }
        @media (prefers-color-scheme: dark) {
          :root { --paper: #14181f; --ink: #dfe4ee; --quiet: #9aa5b8; --line: #343c4b; --shade: #1e2430; --link: #7cb8f5; }
        }
        * { box-sizing: border-box; }
        html { -webkit-text-size-adjust: 100%; scroll-padding-top: 1rem; }
        body { margin: 0; background: var(--paper); color: var(--ink); font: 1.0625rem/1.6 system-ui, sans-serif; }
        main { max-width: 52rem; margin: 0 auto; padding: 1.5rem 1.25rem 4rem; overflow-wrap: break-word; }
        header { text-align: center; }
        h1, h2, h3, h4, h5, h6 { line-height: 1.25; margin: 2em 0 0.6em; }
        h1 { font-size: 2rem; margin-top: 0.8em; }
        h2 { font-size: 1.5rem; padding-bottom: 0.25em; border-bottom: 1px solid var(--line); }
        h3 { font-size: 1.2rem; }
        h4, h5, h6 { font-size: 1rem; }
        a { color: var(--link); }
        a:focus-visible { outline: 2px solid var(--link); outline-offset: 2px; }
        img { max-width: 100%; height: auto; vertical-align: middle; }
        code { font: 0.9em ui-monospace, Consolas, Menlo, monospace; background: var(--shade); border-radius: 4px; padding: 0.1em 0.3em; }
        pre { background: var(--shade); border-radius: 8px; padding: 0.9rem 1rem; overflow-x: auto; line-height: 1.45; }
        pre code { background: none; padding: 0; }
        blockquote { margin: 1em 0; padding: 0 1rem; border-left: 4px solid var(--line); color: var(--quiet); }
        li { margin: 0.25em 0; }
        hr { border: 0; border-top: 1px solid var(--line); margin: 2.5rem 0 1.5rem; }
        .table { overflow-x: auto; margin: 1em 0; }
        table { border-collapse: collapse; }
        th, td { border: 1px solid var(--line); padding: 0.4em 0.7em; text-align: left; vertical-align: top; overflow-wrap: normal; }
        th { background: var(--shade); }
        .center { text-align: center; }
        .right { text-align: right; }
        footer { margin-top: 2rem; color: var(--quiet); font-size: 0.9rem; }
        .book > article + article { margin-top: 4rem; }
        @supports selector(:has(a)) {
          .book:not(:target) > article:not(:target, :has(:target)) { display: none; }
          .book:not(:target, :has(:target)) > article:first-child { display: block; }
          .book:target > footer { display: none; }
          .book:not(:target) > article { margin-top: 0; }
        }
        @media print { .book > article { display: block; break-before: page; } footer { display: none; } }
        """;
}
