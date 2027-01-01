#!/usr/bin/env python3
"""A picture of a page of the wiki, about as GitHub shows it, for docs/wiki.md.

  tools/wiki_page.py PAGE FILE [HEIGHT]      tools/wiki_page.py Halberd /tmp/halberd.png 1900

It needs python3 with "markdown", and node with playwright."""
import re
import subprocess
import sys
import tempfile
from pathlib import Path

import markdown

WIKI = Path(__file__).resolve().parent.parent / "wiki"
STYLE = """body{margin:0;font:16px/1.5 Inter,'Liberation Sans',Arial,sans-serif;color:#1f2328}h1{font-weight:400;font-size:32px;margin:0;padding:24px 40px 18px;border-bottom:1px solid #d1d9e0}
.all{display:grid;grid-template-columns:864px 1fr;gap:32px;padding:24px 40px}h2{font-size:24px;margin:24px 0 16px;padding-bottom:7px;border-bottom:1px solid #d1d9e0b3}a{color:#0969da;text-decoration:none}p,ul{margin:0 0 16px}
table{border-collapse:collapse;margin-bottom:16px}table[align=right]{float:right;margin-left:16px;background:#fff}td,th{border:1px solid #d1d9e0;padding:6px 13px}tr:nth-child(2n){background:#f6f8fa}img{max-width:100%;vertical-align:middle}
.side{border:1px solid #d1d9e0;border-radius:6px;padding:16px;font-size:14px;align-self:start}ul{padding-left:28px}"""


def html(name):
    text = re.sub(r"^(\s*- )", r"\1", (WIKI / f"{name}.md").read_text(encoding="utf8"), flags=re.M)
    return markdown.markdown(text, extensions=["tables", "sane_lists"])


def main():
    page, out, high = sys.argv[1], Path(sys.argv[2]).resolve(), int(sys.argv[3]) if len(sys.argv) > 3 else 1900
    with tempfile.NamedTemporaryFile("w", suffix=".html", dir=WIKI, encoding="utf8") as file:  # beside the pictures
        file.write(f"<meta charset=utf8><style>{STYLE}</style><h1>{page.replace('-', ' ')}</h1><div class=all><div>{html(page)}</div><div class=side>{html('_Sidebar')}</div></div>")
        file.flush()
        subprocess.run(["node", "-e", f"""const {{chromium}}=require('playwright');(async()=>{{const b=await chromium.launch(),p=await b.newPage({{viewport:{{width:1280,height:{high}}}}});
await p.goto('file://{file.name}');await p.screenshot({{path:{str(out)!r}}});await b.close()}})()"""], check=True)


if __name__ == "__main__":
    main()
