# Sistema de diseño Studio en CopyMaster

CopyMaster es una aplicación WPF, no una página web. El equivalente nativo del
`StudioProvider`, los tokens `--studio` y `data-studio` es
`native/StudioProvider.cs`, que se registra en `Application.Resources` al
iniciar la aplicación.

## Tokens

| Grupo | Claves de recurso | Uso |
| --- | --- | --- |
| Color | `Studio.Color.Background`, `Surface`, `SurfaceRaised`, `Text`, `TextMuted`, `Border`, `Accent`, `OnAccent`, `Selected`, `Success`, `Danger` | Los asigna `ThemeManager.Apply` con la paleta activa |
| Radio | `Studio.Radius.Control` (8), `Card` (10), `Panel` (16), `Badge` (6) | Botones, tarjetas y paneles de la interfaz |
| Espaciado | `Studio.Spacing.Xs` (4), `Sm` (6), `Md` (10), `Lg` (16), `Xl` (20) | Ritmo de la interfaz |
| Tipografía | `Studio.FontFamily` (Segoe UI Variable/Segoe UI) y `Studio.Typography.Caption` (9), `Body` (11), `Title` (14) | Texto real de WPF |

`StudioProvider.Apply(app)` registra el proveedor, la versión y los tokens no
de color. `StudioProvider.SetColors(...)` los actualiza cada vez que cambia el
tema o el acento. `UiKit` toma la familia tipográfica de
`StudioProvider.FontFamilyName`; las tarjetas de la paleta y los paneles usan
`StudioProvider.Radius("Card"|"Panel")`; las tarjetas de Ajustes → Sistema usan
directamente `Studio.Color.*`.

## Dónde se ve

Ajustes → **Sistema** → sección **Diseño y autoría** muestra
«Sistema Studio 1.0 · interfaz WPF nativa». El pie de Ajustes mantiene la
autoría clicable de eddydktslorp.

![Ajustes con la sección Sistema y Studio](screenshots/settings.png)
