# Referencia de Figma: "Gritty Culture Blog (Community)"

Plantilla de la comunidad de Figma hecha con Figma Sites; su contenido de ejemplo se llama "Grain Archive". Se usa **solo como guía de estructura y composición** para el rediseño de la web de Sui (Prompt 04). No se copian imágenes, textos, nombre ni recursos gráficos, ni su paleta.

- Enlace (solo referencia): `https://www.figma.com/site/YGVeVdaFb7By1G6JSWJuoX/Gritty-Culture-Blog--Community-`
- Material revisado: `INS/figma/general.png`, una exportación del lienzo completo (1209x773 px) con la miniatura, la página de estilos y las páginas Inicio, `/archive`, `/article/...` y `/about`, cada una en escritorio, tablet y móvil. La resolución alcanza para leer estructura, jerarquía y ritmo, no para medir tamaños exactos ni leer el texto pequeño.
- `INS/figma/` no se versiona (`.gitignore`): son capturas de una plantilla de terceros con fotografías ajenas.
- **Licencia:** la exportación no muestra ninguna. Los archivos de Figma Community suelen publicarse con CC BY 4.0, pero no se pudo comprobar desde aquí: queda pendiente de confirmar en la página de la plantilla. Como solo se toman patrones de estructura (no activos), Sui no depende de esa licencia.

## 1. Estructura de páginas

| Página | Composición (de arriba abajo) |
|---|---|
| Inicio | Cabecera mínima. Entrada a sangre completa: imagen grande con el nombre de la marca enorme superpuesto abajo a la izquierda. Rejilla de tarjetas 2x2 (imagen + pie con título y fecha sobre una franja oscura). Enlace "View all" centrado en cursiva serif. Bloque destacado sobre fondo oscuro con textura (titular grueso de dos líneas + una pieza grande centrada). Bloque claro con titular grueso y una tabla de columnas separadas por líneas finas discontinuas. Bloque de llamada a la acción. Pie con la marca enorme |
| `/archive` | Título de página grande y centrado. Rejilla de tarjetas 2 columnas (8 tarjetas). Cierre "End of feed" en cursiva serif centrada. Llamada a la acción. Pie |
| `/article/...` | Título grueso centrado de varias líneas, firma y fecha en cursiva serif. Imagen principal. Cuerpo de texto en un panel claro de columna estrecha. Tres tarjetas relacionadas. Llamada a la acción. Pie |
| `/about` | Título grande centrado. Franja horizontal de objetos (collage). Filas de dos columnas: etiqueta pequeña a la izquierda y párrafo a la derecha; imagen con texto al lado. Llamada a la acción. Pie |
| Estilos | Titulares H1 a H3 en sans muy gruesa, H4 en cursiva serif, tamaños de texto. Muestras de color. Botones de navegación en píldora (activo y en reposo). Tarjetas con imagen y pie. Botones "View all" en cursiva (claro y de color). Botones pequeños oscuros. Filas de tabla. Variantes del bloque de llamada a la acción. Variantes del pie para escritorio, tablet y móvil. Biblioteca de imágenes |

## 2. Navegación
- Cabecera muy ligera: un logotipo pequeño a la izquierda y **tres botones en forma de píldora** centrados, cada uno de un color.
- La misma cabecera en todas las páginas y en los tres tamaños; en móvil las píldoras se mantienen y se reducen.
- El pie repite la navegación como columnas de enlaces pequeños a la derecha de la marca enorme.

## 3. Patrones de composición
- **Entrada fuerte:** una sola imagen o un titular enorme ocupa la primera pantalla; el nombre de la marca es el elemento más grande.
- **Bloques claros y separados:** cada sección es una franja de ancho completo con su propio fondo (oscuro, claro o de color) y un titular grueso arriba a la izquierda. Nunca hay dos ideas en el mismo bloque.
- **Rejillas de tarjetas** de 2 columnas en escritorio y tablet, 1 en móvil. La tarjeta es imagen + pie corto; el texto va sobre una franja oscura semitransparente.
- **Encabezado de sección + enlace "ver todo" en cursiva serif**, centrado o al final de la sección.
- **Bloque grande de llamada a la acción** casi al final de cada página: rectángulo de color plano, titular en cursiva serif, una línea de apoyo y un único botón pequeño oscuro (con remaches decorativos en las esquinas).
- **Pie con el nombre de la marca enorme**, pegado al borde inferior y casi recortado, con enlaces diminutos en columnas.
- **Cierres de lista** en cursiva serif ("fin de la lista") en vez de dejar el contenido cortado.

## 4. Tipografía
- Contraste fuerte de dos familias: **sans geométrica muy gruesa** para titulares (interlineado apretado, dos o tres líneas cortas) y **serif en cursiva** para acentos (enlaces "ver todo", titulares del bloque de llamada a la acción, firmas y fechas, cierres).
- El texto corrido es pequeño, en sans normal, y se coloca en columnas estrechas.
- La jerarquía la marca el tamaño, no el color: casi todo es blanco o negro.

## 5. Ritmo y espacios
- Mucho aire vertical entre bloques; poco dentro de cada uno.
- Un ancho de contenido limitado para el texto (el panel claro del artículo, las filas de `/about`) y bloques de color a sangre o casi a sangre.
- Las rejillas usan un espacio entre tarjetas pequeño y constante, menor que el espacio entre secciones.

## 6. Escritorio, tablet y móvil
- **Escritorio:** rejillas de 2 columnas anchas, titulares enormes, filas etiqueta/párrafo en dos columnas, la marca del pie en dos líneas.
- **Tablet:** las mismas 2 columnas, más estrechas; las filas de dos columnas se mantienen y la marca del pie pasa a una línea.
- **Móvil:** todo a 1 columna, titulares más pequeños pero aún gruesos, el bloque de llamada a la acción ocupa el ancho completo, la marca del pie se reduce y los enlaces se apilan.

## 7. Qué toma Sui y qué no

| Se toma | Cómo queda en Sui |
|---|---|
| Navegación con píldoras | `NavPills`: la sección activa en `--sui-lime-300` con texto oscuro y el resto con borde `--sui-moss-700` |
| Entrada fuerte | Inicio con titular enorme en Geist gruesa, acento en Instrument Serif cursiva y la imagen del tulipán con degradado a negro |
| Rejillas y encabezados con "Ver todo" en cursiva | `SectionHeader` + tarjetas en rejilla de 12/8/4 columnas |
| Bloque grande de llamada a la acción | `CtaBlock` en crema (`--sui-cream`) con titular en cursiva serif y un botón oscuro; sin remaches |
| Pie con la marca enorme | `WordmarkFooter`: "sui" enorme en Instrument Serif, recortado por abajo, con enlaces pequeños |
| Titulares gruesos + cursiva serif | Geist 700/800 para titulares, Instrument Serif cursiva para acentos |
| Tres versiones por página | Comprobado en 1440, 834 y 390 px |
| Página de estilos | `docs/DISENO.md` |

**No se toma:** la paleta naranja, blanca, negra y verde (Sui usa solo los tokens del tulipán); las fotografías, los textos, el nombre "Grain Archive" ni ningún recurso gráfico; los remaches y texturas del bloque de llamada a la acción; los fondos claros de sección (Sui es oscura de punta a punta).
