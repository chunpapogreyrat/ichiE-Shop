---
name: ichiE Shop
colors:
  surface: '#f8f9ff'
  surface-dim: '#d8dae1'
  surface-bright: '#f8f9ff'
  surface-container-lowest: '#ffffff'
  surface-container-low: '#f1f3fb'
  surface-container: '#eceef5'
  surface-container-high: '#e6e8ef'
  surface-container-highest: '#e0e2ea'
  on-surface: '#181c21'
  on-surface-variant: '#414751'
  inverse-surface: '#2d3136'
  inverse-on-surface: '#eff0f8'
  outline: '#717783'
  outline-variant: '#c0c7d3'
  surface-tint: '#0060a8'
  primary: '#005ea4'
  on-primary: '#ffffff'
  primary-container: '#1777c9'
  on-primary-container: '#fdfcff'
  inverse-primary: '#a1c9ff'
  secondary: '#1960a6'
  on-secondary: '#ffffff'
  secondary-container: '#7ab3ff'
  on-secondary-container: '#00447e'
  tertiary: '#874f00'
  on-tertiary: '#ffffff'
  tertiary-container: '#a96400'
  on-tertiary-container: '#fffbff'
  error: '#ba1a1a'
  on-error: '#ffffff'
  error-container: '#ffdad6'
  on-error-container: '#93000a'
  primary-fixed: '#d2e4ff'
  primary-fixed-dim: '#a1c9ff'
  on-primary-fixed: '#001c38'
  on-primary-fixed-variant: '#004880'
  secondary-fixed: '#d4e3ff'
  secondary-fixed-dim: '#a4c9ff'
  on-secondary-fixed: '#001c39'
  on-secondary-fixed-variant: '#004883'
  tertiary-fixed: '#ffdcbd'
  tertiary-fixed-dim: '#ffb86f'
  on-tertiary-fixed: '#2c1600'
  on-tertiary-fixed-variant: '#693c00'
  background: '#f8f9ff'
  on-background: '#181c21'
  surface-variant: '#e0e2ea'
typography:
  display-lg:
    fontFamily: Nunito Sans
    fontSize: 48px
    fontWeight: '800'
    lineHeight: 56px
    letterSpacing: -0.02em
  headline-lg:
    fontFamily: Nunito Sans
    fontSize: 32px
    fontWeight: '700'
    lineHeight: 40px
  headline-lg-mobile:
    fontFamily: Nunito Sans
    fontSize: 24px
    fontWeight: '700'
    lineHeight: 32px
  headline-md:
    fontFamily: Nunito Sans
    fontSize: 20px
    fontWeight: '700'
    lineHeight: 28px
  body-lg:
    fontFamily: Nunito Sans
    fontSize: 18px
    fontWeight: '400'
    lineHeight: 28px
  body-md:
    fontFamily: Nunito Sans
    fontSize: 16px
    fontWeight: '400'
    lineHeight: 24px
  label-lg:
    fontFamily: Nunito Sans
    fontSize: 14px
    fontWeight: '700'
    lineHeight: 20px
    letterSpacing: 0.01em
  label-md:
    fontFamily: Nunito Sans
    fontSize: 12px
    fontWeight: '600'
    lineHeight: 16px
rounded:
  sm: 0.25rem
  DEFAULT: 0.5rem
  md: 0.75rem
  lg: 1rem
  xl: 1.5rem
  full: 9999px
spacing:
  nav_rail_width: 220px
  top_bar_height: 64px
  container_gutter: 24px
  grid_gap: 20px
  stack_sm: 8px
  stack_md: 16px
  stack_lg: 32px
---

## Brand & Style

The design system is centered on a "Collector-First" philosophy, blending the excitement of hobby culture with the reliability of a high-end retail experience. The visual language is clean, modern, and approachable, specifically tailored for the Gunpla and Tokusatsu community in Vietnam. 

The aesthetic style is **Corporate / Modern** with a **Soft / Friendly** twist. It utilizes generous whitespace to let high-detail product photography breathe, while employing rounded geometry to evoke a sense of playfulness and accessibility. The interface prioritizes trust through structured layouts and professional polish, ensuring that high-value collectors feel secure in their transactions.

## Colors

The palette is anchored by a trustworthy Brand Blue, used for primary actions and brand identity. Surfaces utilize a tiered system of off-whites and pale blues to create subtle depth without relying on heavy borders.

- **Primary:** Brand Blue (#378ADD) drives the core interactions. Use the Dark Variant (#185FA5) for active states and high-contrast text.
- **Surfaces:** Pure White is reserved for product cards and main containers. Light Blue-Gray (#F5F8FC) provides the base background for the application, while Pale-Blue (#E6F1FB) is used for subtle highlights and hover states.
- **Accents:** Red (#E24B4A) is used strictly for urgency (Sales, Out of Stock, Discounts). Amber (#EF9F27) is the primary badge color for "Pre-order" and "New Arrival" status.
- **Typography:** Dark Slate (#1F2733) provides high legibility for product names and prices. Muted Gray (#5F6B7A) is used for secondary metadata and technical specifications.

## Typography

This design system utilizes **Nunito Sans** for all roles. The rounded terminals of the typeface complement the physical curves of plastic model kits and toy packaging.

- **Headlines:** Use Bold (700) or ExtraBold (800) weights for all titles. Prices should always be rendered in Bold to ensure clarity.
- **Body:** Use Regular (400) for product descriptions. Maintain generous line height (1.5x) to improve readability of technical Gunpla specs.
- **Labels:** Use SemiBold or Bold for UI elements like buttons, badges, and category chips.
- **Language Handling:** Ensure Japanese character sets (for product names like "機動戦士ガンダム") are rendered with a complementary rounded gothic font when mixed with Vietnamese text.

## Layout & Spacing

The design system follows a structured, desktop-first layout that prioritizes ease of navigation through large inventories.

- **Navigation Rail:** A fixed 220px vertical sidebar on the left contains the primary category tree (Gunpla, Tokusatsu, Figures).
- **Top Brand Bar:** A slim 64px header houses the search bar, user profile, and cart.
- **Main Content:** A fluid area to the right of the rail. Content is organized on a 12-column grid with 20px gutters.
- **Spacing Rhythm:** Use a base-8 scale (8px, 16px, 24px, 32px, 48px, 64px) for all margins and paddings to maintain vertical rhythm.
- **Breakpoints:**
  - **Mobile (<768px):** The Left Rail collapses into a bottom navigation bar or a hamburger menu. The layout becomes a single-column scroll.
  - **Tablet (768px - 1024px):** The Rail collapses into a slim icon-only bar (~72px).

## Elevation & Depth

Hierarchy is established through **Tonal Layering** and **Ambient Shadows**.

- **Level 0 (Background):** Light Blue-Gray (#F5F8FC). Used for the base canvas.
- **Level 1 (Surfaces):** Pure White (#FFFFFF). Used for cards and content sections. These surfaces feature a very soft, diffused shadow (0px 4px 20px rgba(31, 39, 51, 0.05)).
- **Level 2 (Interaction):** On hover, product cards lift slightly using a more pronounced shadow (0px 8px 24px rgba(31, 39, 51, 0.12)) and a subtle -4px Y-axis translation.
- **Level 3 (Overlays):** Modals and dropdown menus use a semi-transparent backdrop blur (12px) to maintain context while focusing user attention.

## Shapes

The shape language is consistently rounded to reflect a "friendly and safe" shopping environment.

- **Containers & Cards:** Use a 20px radius (`rounded-xl` equivalent) for product cards and main content containers.
- **Interactive Elements:** Buttons and Input fields are **Pill-shaped** (fully rounded) to differentiate them from static content containers.
- **Badges:** Small informational badges (Pre-order, Hot) use a smaller 8px radius to maintain legibility at small scales.

## Components

- **Buttons:** 
  - *Primary:* Pill-shaped, #378ADD background, white text. Hover state: #185FA5.
  - *Secondary:* Pill-shaped, 1.5px border #378ADD, transparent background, #378ADD text.
- **Product Cards:**
  - White background, 20px corner radius, subtle shadow.
  - Image takes top 60% of card, followed by product name in Dark Slate and price in Primary Blue.
  - Include a "Add to Cart" icon button in the bottom right corner.
- **Badges (Nhãn):**
  - "Mới" (New) and "Pre-order": Amber/Yellow (#EF9F27) background, white text.
  - "Giảm giá" (Sale): Red (#E24B4A) background, white text.
- **Input Fields:**
  - Fully rounded (pill), 1.5px border in Muted Gray, White background. Focused state uses Brand Blue border.
- **Lists:**
  - Left Rail navigation items use a 12px rounded hover state in Pale-Blue (#E6F1FB) with an active vertical indicator bar in Primary Blue.
- **Currency Display:**
  - Prices should always follow the format: `[Amount] đ` (e.g., 1.200.000 đ).
