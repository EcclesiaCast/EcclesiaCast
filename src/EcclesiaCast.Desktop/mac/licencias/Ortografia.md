# El corrector de ortografía de EcclesiaCast para Mac

Va dentro del programa y funciona sin internet. Son tres piezas.

## El diccionario de español

- **Qué es:** el diccionario `es_AR` de LibreOffice (proyecto RLA-ES, versión
  2.9), archivos `es_AR.dic` y `es_AR.aff`, tal como los publica LibreOffice.
  EcclesiaCast no les cambia nada.
- **De dónde sale:** <https://github.com/LibreOffice/dictionaries>, carpeta
  `es`, commit `762abe74008b94b2ff06db6f4024b59a8254c467`. El proyecto original
  está en <https://github.com/sbosio/rla-es>.
- **Autores:** Santiago Bosio, que lo empezó y lo coordina, y la comunidad de
  RLA-ES: Richard Holt, Marcelo Garrone, Kevin Hendricks, Juan Rey Saura,
  Carlos Dávila, Román Gelbort, J. Eduardo Moreno, Gonzalo Higuera Díaz,
  Ricardo Palomares Martínez, Sergio Medina, Ismael Olea, Alejandro Moreno,
  Alexandro Colorado, Andrés Sánchez, Juan Rafael Fernández García,
  eksperimental, Ezequiel (ezeperez26), KNTRO, Ricardo Berlasso, Edward
  Villegas-Pulgarin (cosmocalibur) y otros.
- **Licencia:** a elección, GNU GPL 3 o posterior, GNU LGPL 3 o posterior, o
  MPL 1.1 o posterior. EcclesiaCast lo usa con la **GPL 3**, la misma del
  programa (texto completo en `EcclesiaCast-GPL-3.0.txt`).

## La biblioteca que lo lee

- **Qué es:** `WeCantSpell.Hunspell` 7.0.1, la versión para .NET de Hunspell,
  tal como la publica su autor en NuGet.
- **De dónde sale:** <https://github.com/aarondandy/WeCantSpell.Hunspell>.
  Viene de Hunspell (<https://github.com/hunspell/hunspell>), © 2002-2005 Kevin
  Hendricks y Németh László, con otros colaboradores.
- **Licencia:** a elección, MPL 1.1, GNU GPL 2 o posterior, o GNU LGPL 2.1 o
  posterior. EcclesiaCast la usa con la **GPL**, en su versión 3. El aviso
  completo, tal como viene en el paquete, está en `Hunspell.txt`.

## Las palabras de iglesia

La lista de lo que a ese diccionario le falta (voseo, «vosotros», nombres de la
Biblia y vocabulario de iglesia) la hizo el proyecto EcclesiaCast y tiene la
licencia del programa, GPL 3.
