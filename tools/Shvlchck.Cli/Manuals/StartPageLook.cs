// 261229_code
// 261229_documentation
namespace Shvlchck.Cli.Manuals;

/// <summary>How the start page looks. It has the colors of the pages of the manuals, on a phone and a large screen.</summary>
internal static class StartPageLook
{
    public const string Style = """
        :root { --paper: #ffffff; --ink: #1d2330; --quiet: #5a6478; --line: #d6dbe5; --shade: #f2f4f8; --link: #0b63b5; --red: #a11d22; }
        @media (prefers-color-scheme: dark) {
          :root { --paper: #14181f; --ink: #dfe4ee; --quiet: #9aa5b8; --line: #343c4b; --shade: #1e2430; --link: #7cb8f5; --red: #e0555a; }
        }
        * { box-sizing: border-box; }
        html { -webkit-text-size-adjust: 100%; }
        body { margin: 0; background: var(--paper); color: var(--ink); font: 1.0625rem/1.55 system-ui, sans-serif; }
        main { max-width: 66rem; margin: 0 auto; padding: 2rem 1.25rem 4rem; overflow-wrap: break-word; }
        header { text-align: center; }
        header img { width: 132px; height: 132px; border-radius: 14px; }
        header p { color: var(--quiet); max-width: 34rem; margin: 0 auto; }
        h1 { font-size: 2.25rem; line-height: 1.2; margin: 0.6rem 0 0.25rem; }
        h2 { font-size: 1.45rem; margin: 3rem 0 1rem; padding-bottom: 0.3rem; border-bottom: 3px solid var(--red); }
        h2 a { color: inherit; text-decoration: none; }
        h2 a:hover { color: var(--link); }
        h3 { font-size: 1rem; margin: 0 0 0.4rem; }
        a { color: var(--link); }
        a:focus-visible { outline: 2px solid var(--link); outline-offset: 2px; }
        img { max-width: 100%; height: auto; }
        ul { list-style: none; margin: 0; padding: 0; }
        .grid { display: grid; gap: 0.8rem; grid-template-columns: repeat(auto-fill, minmax(min(100%, 19rem), 1fr)); }
        .start { grid-template-columns: repeat(auto-fit, minmax(min(100%, 24rem), 1fr)); }
        .card { display: flex; flex-direction: column; gap: 0.3rem; height: 100%; padding: 0.9rem 1.1rem; background: var(--shade); border: 1px solid var(--line); border-radius: 12px; color: var(--ink); text-decoration: none; }
        .card:hover { border-color: var(--link); }
        .card strong { color: var(--link); }
        .card span { color: var(--quiet); font-size: 0.95rem; line-height: 1.45; }
        .start .card { border-left: 6px solid var(--red); padding: 1.2rem 1.4rem; }
        .start strong { font-size: 1.25rem; }
        .editor { display: flex; gap: 2rem; align-items: flex-start; }
        .editor > a { flex: none; width: 220px; }
        .editor > div { flex: 1; columns: 15rem; column-gap: 1.5rem; }
        .editor section { break-inside: avoid; margin-bottom: 1.2rem; }
        .editor li a { display: block; padding: 0.18rem 0; }
        .games { display: grid; gap: 0.8rem; grid-template-columns: repeat(auto-fill, minmax(7.5rem, 1fr)); text-align: center; }
        .games a { display: block; text-decoration: none; font-size: 0.95rem; }
        .games img { display: block; width: 100%; }
        footer { margin-top: 3rem; padding-top: 1rem; border-top: 1px solid var(--line); font-size: 0.9rem; text-align: center; }
        @media (max-width: 40rem) { .editor { flex-direction: column; align-items: center; } .editor > div { width: 100%; } }
        """;
}
