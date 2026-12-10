# The course proposal

`build-proposal.js` is the source. The Word file, the PDF and the Google Docs paste
file are all made from it; never edit the .docx by hand.

| File | What it is |
|---|---|
| `Proposal.pdf`, `Proposal.docx` | the version submitted on 2026-10-28 (kept as it was) |
| `Proposal-updated.*` | an intermediate revision, superseded |
| `Proposal-2026-12.docx`, `.pdf` | **the current version** (2026-12-09): brought up to the December state of the project and rewritten in plain English |
| `figures/` | the pictures (`f_*` screenshots, `p_*` proposal figures, `d_*` rendered diagrams) |
| `diagrams/*.dot` | Graphviz sources of the `d_*` figures |
| `tools/` | the docx-js dependency (`package.json`) and the two helpers for the Google Docs paste file |

## What the script holds

The prose is in the `P()`, `B()`, `N()` and `EQ()` calls, the `TABLE()` cells and the
`FIGURE()` captions. Inline markup: `**bold**`, `*italic*`, backticks for code. Body order:
cover, abstract, contents, 1–5, references, the AI declarations appendix, the glossary.

- **The AI Declarations & Personal Learnings appendix (`declarations`) is the student's own
  writing. Keep it word for word.**
- The cover carries the student's name and ID: never send them to an outside service.
- The style is plain, connected English: short sentences, each paragraph leading into the
  next, technical words explained the first time. Facts, numbers and citations must match
  `CLAUDE.md` and the results under `Results/`.

## Building

1. **Word file.** Once: `cd Docs/proposal/tools && npm install`. Then, from `tools/`:

   ```
   cp ../build-proposal.js . && node build-proposal.js
   ```

   It writes `Docs/proposal/Proposal-2026-12.docx` (the script's `ROOT` is absolute).
   `OUT=<name>.docx` writes another name, which you need when the student has the file open in
   Word (EBUSY).
2. **Diagrams**, only if a `.dot` changed:
   `dot -Tpng -Gdpi=200 diagrams/<name>.dot -o figures/d_<name>.png`. Labels use `\n`
   escapes; a shell heredoc can turn them into real newlines, which breaks the label.
3. **PDF.** Word through COM in PowerShell: `New-Object -ComObject Word.Application`, open the
   docx, `TablesOfContents | % { $_.Update() }`, `Fields.Update()`, `Save()`, then
   `SaveAs2('<path>.pdf', 17)`. Compare the `WINWORD` process IDs before and after: if no new
   process appeared, or `Documents.Count` is above 0, you are in the student's own Word; close
   nothing and stop. Never call `Quit()` on their instance.
4. **Google Docs paste file.** In the same Word session, `SaveAs2('<dir>\p.htm', 10)`
   (filtered HTML). Then:

   ```
   python tools/inline_images.py <dir> figures
   python tools/strip_toc.py <dir>/p_inline.htm
   ```

   The first swaps Word's GIF copies for the original PNGs as base64 (in figure order:
   p_flow3, p_core, f_build, f_raid_plan, f_wave2, d_architecture, d_tick, d_director, f_wave;
   change the list in the script if the figures change). The second removes the table of
   contents, whose page numbers would be wrong in Docs. The student opens `p_inline.htm` in
   Chrome, copies all of it, pastes it into the shared Google Doc, then adds a contents table
   there (Insert → Table of contents).
5. Read the PDF (38 pages on 2026-12-09, no blank pages) and copy the docx, PDF and paste file to the
   student's Downloads folder, which is where they pick them up.
