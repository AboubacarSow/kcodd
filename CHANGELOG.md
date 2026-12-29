# Changelog

All notable changes to **KCodd** will be documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and this project adheres to [Semantic Versioning](https://semver.org/).

---

## [Unreleased]

### Planned
- Duplicate elimination (δ)
- Aggregation & grouping (γ)
- AST visualization and its optimization
- Explicit error messages
- Tests for each layer (Lexer, Parser, SqlGenerator)

---
## [1.0.2] - 2026-10-16

### Added

* LaTeX rendering layer (`src/latex`, namespace `LaTeXLayer`): renders any parsed AST as LaTeX
  (`LaTeXGenerator`, `LaTeXOptions`, `LaTeXOutputFormat`)
* Textbook operator mapping: ⋈ `\bowtie`, ⋈θ with its condition as a subscript, ⟕ `\ltimes`,
  ⟖ `\rtimes`, ⟗ `\bowtie\!\bowtie`, × `\times`, ÷ `\div`, ∪ `\cup`, ∩ `\cap`,
  − `\setminus`, σ `\sigma`, π `\pi`, ρ `\rho`, ∧ `\land`, ∨ `\lor`, ¬ `\lnot`, ≠ `\neq`, ≥ `\geq`, ≤ `\leq`
* Three output formats: bare expression (KaTeX / MathJax), `\[ … \]` display, and a standalone
  compilable LaTeX document
* `TranspilerService.Run(input)` returning SQL, LaTeX and the AST together
  (`TranspilationResult`), plus `RenderLaTeX(ast)`
* Blazor playground: SQL / LaTeX tabs on every result, KaTeX rendering, raw LaTeX source and
  a copy button for whichever tab is active
* Blazor playground: real-time input preview — the input is labelled grammar or LaTeX next to the
  `expression` label and LaTeX is typeset through KaTeX as it is typed, entirely in the frontend
  (no engine call)
* CLI playground: every transpilation now prints its LaTeX form as well
* 18 LaTeX tests covering each operator, literals, escaping, output formats and service integration

### Fixed

* Theta-join conditions containing `∧` no longer collapse into an OR during parsing

### Improved

* `TranspilerService` is a thin, reusable facade: parse, normalize, generate SQL and render LaTeX
  are each available on their own

---
## [1.0.1] - 2026-06-10

### Added

* Cartesian product (×) operator
* Division (÷) operator
* Outer joins: left (⟕), right (⟖), full (⟗)
* Transformer layer for query processing and transformation

### Fixed

* Nested expression parsing and evaluation issues causing failures at deeper nesting levels (e.g., `Expected RPAREN, got EOF`)
* Improved robustness of deeply nested relational algebra expressions

### Improved

* Overall stability and reliability of the query pipeline



## [1.0.0] - 2026-05-16

### Added
- Relational Algebra → SQL transpilation engine
- Lexer, parser, and AST pipeline
- SQL generation from AST
- Interactive Blazor playground
- CLI playground
- Selection, projection,rename, natural join,theta join, union, intersection, and difference operators
- Query history support
- Dark/light theme support
- Unit and end-to-end tests
