# KCodd

<p align="center">
  <img src="assets/kcodd_logo.svg" width="450"/>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/version-1.0.2-blue" alt="Version"/>
  <img src="https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet" alt=".NET 9"/>
  <img src="https://img.shields.io/badge/license-MIT-green" alt="License"/>
  <a href="https://kcodd.onrender.com">
    <img src="https://img.shields.io/badge/playground-live-brightgreen?logo=render" alt="Playground"/>
  </a>
  <img src="https://img.shields.io/github/last-commit/AboubacarSow/kcodd" alt="Last Commit"/>
</p>
<p align="center">
  <strong>Relational Algebra → SQL Transpiler</strong>
</p>

<p align="center">
  π  σ  ⋈  ρ  ∪  ∩
</p>

<p align="center">
  A lightweight compiler-style engine for parsing relational algebra expressions,
  building ASTs, and transpiling them into SQL queries.
</p>

---

> *Kern* — the core beneath everything.  
> *Codd* — Edgar F. Codd, who gave the relational model to the world.

KCodd is a relational algebra engine born from curiosity about database internals — how queries really work beneath the surface of SQL.

It parses relational algebra expressions, builds Abstract Syntax Trees (ASTs), and generates readable SQL targeting standard SQL dialects.

---

## Live Playground

Try it out → [kcodd.onrender.com](https://kcodd.onrender.com)

---
### Supported Operators

| Operator | Symbol | Status |
|---|---|---|
| Selection | σ | ✅ |
| Projection | π | ✅ |
| Rename | ρ | ✅ |
| Natural Join | ⋈ | ✅ |
| Theta Join | ⋈θ | ✅ |
| Union | ∪ | ✅ |
| Intersection | ∩ | ✅ |
| Difference | − | ✅ |
| Product Cartesien | ×| ✅ |
| Division | ÷ | ✅ |



---

## Project Context

KCodd is a relational algebra → SQL transpiler focused on
compiler-style query processing.

It parses relational algebra expressions, builds Abstract Syntax Trees (ASTs),
and generates readable SQL targeting standard SQL dialects.

The project explores:
- relational theory
- compiler architecture
- parsing systems
- AST transformations
- query generation
- database internals

---


## Highlights

- Relational Algebra → SQL transpilation
- Compiler-style architecture (Lexer → Parser → AST → Transformer → SQL)
- Introduced Transformer layer for query processing
- LaTeX rendering of every expression (KaTeX in the playground)
- Real-time LaTeX preview of the input while typing
- Interactive Blazor playground
- Fixed nested expression parsing and evaluation issues
- CLI playground
- E2E and parser testing
- Dark/light theme
- Nested relational algebra expressions

---

## Playground Preview

### Web Playground
<p align="center">
<img src="assets/web-playground.png"  alt="Web playground">
<br>
<br>
<img src="assets/web-playground-1.png" alt="Web playground">
</p>

### CLI Playground
<p align="center">
<img src="assets/cli-playground-2.png" alt="cli playground">
</p>

<p align="center">
<img src="assets/cli-playground-1.png" alt="cli playground">
</p>

<p align="center">
  <img src="assets/cli-playground.png">
</p>



---

## Current Status

> Current version: `v1.0.2`

> **In Active Development** 

---

## ✅ Currently supported Operators

- **Selection (σ)** 

- **Projection (π)**

- **Natural Join (⋈)** 

- **Theta Join (⋈θ)**

- **Rename (ρ)** 

- **Union (∪)** 

- **Intersection (∩)**

- **Difference (−)**

- **Product Cartesien (×)**

- **Division (÷)**


---

## Getting Started

### Prerequisites

- .NET 9 or later


```bash 
git clone https://github.com/AboubacarSow/kcodd.git
```
Or you prefer SSH mode
```bash
git clone git@github.com:AboubacarSow/kcodd.git

```
### Build Solution 
```bash 
dotnet build kcodd.sln
```
### Test 

```bash
dotnet test --project tests/tests.csproj
```
### CLI Playground

```bash
cd playground/cli
dotnet run
```

### Example Queries

```text
σ [age > 18] (Student)

π [name, gpa] (Student)

Student ⋈ Enrolled

Student ⋈θ [Student.id = Enrolled.student_id] Enrolled
```

### Web Playground

```bash
cd playground/webBlazor
dotnet run
```

Open:

```text
https://localhost:7200
```

---

# Examples

## Selection with complex condition

```text
σ [age > 18 ∧ gpa ≥ 3.0] (Student)
```

```sql
SELECT *
FROM Student
WHERE age > 18 AND gpa >= 3.0;
```

---

## Projection after selection

```text
π [name, gpa] (σ [age > 18] (Student))
```

```sql
SELECT DISTINCT name, gpa
FROM Student
WHERE age > 18;
```

---

## Natural Join

```text
Student ⋈ Enrolled
```

```sql
SELECT *
FROM Student
NATURAL JOIN Enrolled;
```

---

## Theta Join

```text
Student ⋈θ [Student.id = Enrolled.student_id] Enrolled
```

```sql
SELECT *
FROM Student
JOIN Enrolled
ON Student.id = Enrolled.student_id;
```

---

## Union

```text
(Student ∪ Alumni)
```

```sql
SELECT *
FROM Student
UNION
SELECT *
FROM Alumni;
```

---

## Intersection

```text
(Student ∩ HonorStudents)
```

```sql
SELECT *
FROM Student
INTERSECT
SELECT *
FROM HonorStudents;
```

---

## Difference

```text
(Student − GraduatedStudents)
```

```sql
SELECT *
FROM Student
EXCEPT
SELECT *
FROM GraduatedStudents;
```

---

## Multi-table pipeline

```text
π [name, title]
(
    Student
    ⋈θ [Student.id = Enrolled.student_id] Enrolled
    ⋈θ [Enrolled.course_id = Course.id] Course
)
```

```sql
SELECT DISTINCT name, title
FROM Student
JOIN Enrolled
    ON Student.id = Enrolled.student_id
JOIN Course
    ON Enrolled.course_id = Course.id;
```

---

# Architecture

## Project Structure


```text
kcodd/
├── src/
│   ├── core/            # AST node definitions and core logic
│   ├── lexer/           # Lexical analysis
│   ├── parser/          # Syntax parsing
│   ├── transformer/     # AST transformation / optimization layer
│   ├── sqlgenerator/    # SQL code generation
│   ├── latex/           # LaTeX rendering of the AST
│   ├── transpiler/      # Main transpilation service
│   └── grammar/         # Formal grammar definitions
│
├── playground/
│   ├── cli/            # Command-line playground
│   └── webBlazor/      # Blazor web playground
│
├── tests/             # Unit and integration tests
```

---

## Transpilation Pipeline

```mermaid
flowchart TD

    A[Relational Algebra Expression]
        --> B[Lexer]

    B --> C[Token Stream]

    C --> D[Parser]

    D --> E[Abstract Syntax Tree]

    E --> F[Transformer Layer]

    F --> G[SQL Generator]

    G --> H[Generated SQL Query]

    E --> I[LaTeX Generator]

    I --> J[LaTeX Expression]
```

---

## Playground Architecture

```mermaid
flowchart LR

    A[CLI Playground]
        --> D[KCodd Core Engine]

    B[Blazor Web Playground]
        --> D

    D --> E[Lexer]

    E --> F[Parser]

    F --> G[AST]

    G --> H[Transformer Layer]

    H --> I[SQL Generator]

    I --> J[SQL Output]
```

---

# LaTeX Rendering

Every expression is also rendered as LaTeX — the form used in textbooks, papers and lecture
notes. The renderer walks the AST directly, so it works on what the parser understood, and the
same output feeds KaTeX in the web playground.

```text
π [name, gpa] (σ [age > 18] (Student))
```

```latex
\mathrm{\pi}_{\mathit{name},\;\mathit{gpa}}\bigl(\mathrm{\sigma}_{\mathit{age} > \texttt{'18'}}\bigl(\mathit{Student}\bigr)\bigr)
```

| Operator | LaTeX |
|---|---|
| Selection σ | `\sigma` with the condition as a subscript |
| Projection π | `\pi` with the attribute list as a subscript |
| Rename ρ | `\rho` with the alias as a subscript |
| Natural join ⋈ | `\bowtie` |
| Theta join ⋈θ | `\bowtie` with the condition as a subscript |
| Left / Right / Full outer join ⟕ ⟖ ⟗ | `\ltimes` / `\rtimes` / `\bowtie\!\bowtie` |
| Cartesian product × | `\times` |
| Division ÷ | `\div` |
| Union ∪ / Intersection ∩ / Difference − | `\cup` / `\cap` / `\setminus` |
| ∧ / ∨ / ¬ / ≠ / ≥ / ≤ | `\land` / `\lor` / `\lnot` / `\neq` / `\geq` / `\leq` |

### Usage

```csharp
using LaTeXLayer;
using LaTeXLayer.Models;

var generator = new LaTeXGenerator();               // bare expression
var latex     = generator.GenerateLaTeX(ast);

// A full document, ready for pdflatex / xelatex
var document = new LaTeXGenerator(new LaTeXOptions
{
    Format = LaTeXOutputFormat.Standalone,
    TrailingPeriod = true
}).GenerateLaTeX(ast);
```

Through the transpiler, SQL and LaTeX come back together:

```csharp
var result = new TranspilerService().Run("σ [age > 18] (Student)");

result.Sql;    // SELECT * FROM Student WHERE (age > 18)
result.LaTeX;  // \mathrm{\sigma}_{\mathit{age} > \texttt{'18'}}\bigl(\mathit{Student}\bigr)
```

Formats: `Expression` (what KaTeX / MathJax expect), `Display` (`\[ … \]`) and `Standalone`
(compilable document). Identifiers are set in `\mathit`, string literals in `\texttt`, and
characters such as `_` are escaped, so column names like `student_id` render correctly.

In the web playground every result has a **SQL / LaTeX** tab pair; the LaTeX tab renders through
KaTeX and shows the raw LaTeX underneath for copying.

The input box has a live preview: the input is labelled **grammar** or **LaTeX** next to the
`expression` label, and a **preview** panel under the editor shows the input as typed. LaTeX input
is typeset through KaTeX as you type it; grammar input is shown verbatim in monospace. Detection
mirrors `LaTeXToRaConverter.LooksLikeLaTeX`, and the preview is frontend-only — it never calls the
engine, so nothing is re-rendered and no parse is attempted until you run the expression.

---

# Grammar

```ebnf
expression ::= projection
             | selection
             | join
             | rename
             | union
             | intersection
             | difference
             | relation
             | "(" expression ")"

projection ::= "π" 
               "[" attribute_list "]"
               "(" expression ")"

selection ::= "σ"
              "[" condition "]"
              "(" expression ")"

natural-join ::= expression ("⋈" | "JOIN") expression

rename ::= "ρ" 
           identifier
           "(" expression ")"

union ::= expression "∪" expression

intersection ::= expression "∩" expression

difference ::= expression "−" expression
```


See [`src/grammar/grammar.ebnf`](src/grammar/grammar.ebnf) for the complete formal grammar.

---

## Planned Features

- Duplicate Elimination (δ)
- Aggregation & Grouping (γ)
- Sorting (τ)
- SQL dialect specialization
- Semantic/schema validation
- Optimized AST
- AST visualization
---

## Design Principles

- **Composability** — operators can nest arbitrarily
- **Set semantics** — pure relational algebra behavior
- **Extensibility** — clean operator-oriented architecture
- **Compiler-oriented design** — lexer → parser → AST → optimization → generation
- **Standards compliance** — targets standard SQL dialects

---

# Current Limitations

- No semantic/schema validation yet
- Targets generic SQL dialects
- No physical query execution engine
- Optimizer currently performs logical rewrites only
- No aggregation support yet

---

# Documentation

- [Relational Algebra Reference](docs/RELATIONAL_ALGEBRA.md)
- [Architecture Notes](docs/architecture.md)
- [Learning Roadmap](docs/learning-roadmap.md)

---

# Why KCodd

The name carries the two ideas that motivated the project.

### Kern

The innermost layer.

The desire to go beneath the ORM, beneath the query planner, beneath SQL syntax itself — down to the mathematical primitives that define relational databases.

### Codd

Edgar F. Codd (1923–2003), IBM researcher and creator of the relational model.

Every modern SQL database traces back to his 1970 paper:

> *A Relational Model of Data for Large Shared Data Banks*

KCodd is a small attempt to understand those foundations directly.


## Contributing

Contributions, feedback, issue reports, and educational usage are welcome.

KCodd was built as a learning-oriented exploration of relational algebra,
compiler design, and database internals.

## License

Distributed under the MIT License.

