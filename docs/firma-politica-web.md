# Política de firma de código para la web (para pegar cuando SignPath apruebe)

SignPath Foundation exige, en la página de inicio y en la de descarga, una
sección que use el término **«Code signing policy»** (puede quedar en inglés
porque es el que ellos buscan), con esta frase, los roles del equipo y el
enlace a la privacidad. **No publicar antes de que aprueben:** diría que la firma
ya existe y hoy el instalador no está firmado.

Condiciones completas: <https://signpath.org/terms>.

## Qué pegar en `sitio/index.html` (antes del `<footer>`) y en la página de descarga

```html
<section class="angosto" id="code-signing-policy">
  <h2>Code signing policy</h2>
  <p>Free code signing provided by <a href="https://signpath.io">SignPath.io</a>, certificate by <a href="https://signpath.org">SignPath Foundation</a>.</p>
  <ul>
    <li>Committers, reviewers and approvers: <a href="https://github.com/alexisperez7">Alexis Pérez</a> (@alexisperez7).</li>
    <li>Privacy policy: <a href="privacidad.html">privacidad.html</a>. El programa no manda datos personales; lo único que cuenta es cuántas instalaciones se usan, de forma anónima y con un interruptor para apagarlo.</li>
  </ul>
</section>
```

Y en el `README.md`, en «Instalar y firma digital»: cambiar «no está firmado»
por la misma frase.

## Antes de pedir la firma, comprobar

- [x] El instalador muestra la política de privacidad y deja elegir si se cuenta
      el uso (versión 1.6.1).
- [ ] Verificación en dos pasos en la cuenta de GitHub (y en la de SignPath).
- [ ] Una sola persona hace todo: el rol de aprobador es Alexis. Si alguna vez se
      suma gente, actualizar la lista.
- [ ] El flujo `.github/workflows/release.yml` pide aprobación manual de cada
      firma (SignPath la exige) y pone nombre y versión del producto en los
      archivos firmados.
