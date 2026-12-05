# Syllabits design system

The supplied attachment contained only the written brief, not the referenced
mockup image, so no `reference.png` could be copied. The brief was treated as
authoritative.

## Tokens

- Brand: `brand-50` through `brand-950`; primary actions use `brand-600`, links
  use the AA-safe `brand-700`, and lavender surfaces use `brand-100/200`.
- Type: self-hosted Poppins 400/500/600/700 with `font-display: swap` and a
  system sans fallback.
- Radius: `rounded-3xl` cards/shell panels, `rounded-2xl` inner controls, and
  fully rounded pills.
- Elevation: `shadow-card` for surfaces and `shadow-soft` for the shell and
  sticky controls.

## Component conventions

`SectionHeader`, `PillButton`, `StatCard`, `CourseCard`, `HeroBanner`,
`ConceptChipRow`, `HintListCard`, `TimestampBadge`, and `Icon` keep the visual
language consistent. SVG icons inherit current color. Selected cards use a
purple ring as well as layout/text cues. Empty and loading states reuse the same
rounded silhouette. Dark mode keeps the gradient identity while moving surfaces
to `brand-900/950`.

Inactive sidebar text is bright enough against the deep gradient, body copy
uses `ink-700`, purple links use `brand-700`, focus rings are always visible,
and decorative transitions respect `prefers-reduced-motion`.
