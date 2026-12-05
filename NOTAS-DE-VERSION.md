# Notas de versión

## v1.0.0-beta.1 — 5 de diciembre de 2026

Primera beta cerrada para testers.

**Cómo instalar**
1. Descarga `NitoAseo-Setup-1.0.0-beta.1.exe` y ábrelo.
2. Esta beta todavía no lleva firma digital, así que Windows puede mostrar «Windows protegió tu PC».
   Pulsa **Más información** y luego **Ejecutar de todas formas**.
3. No necesita permisos de administrador ni tener .NET instalado.

Si prefieres no instalar nada, usa `NitoAseo-portable-1.0.0-beta.1.zip`: descomprímelo y abre `NitoAseo.exe`.
Para comprobar que el archivo no se dañó al bajarlo, compara su huella con `SHA256SUMS.txt`.

**Novedades**
- Funciona sin tener .NET instalado (un solo `.exe` con todo dentro). Ahora usa .NET 10.
- Instalador: aparece en Configuración › Aplicaciones y se desinstala como cualquier programa.
- Botón «Buscar actualizaciones» en Inicio, y aviso en la barra de estado cuando hay versión nueva.
- Registro local de errores (Inicio › Si algo falla). Nunca se envía solo.
- Licencia, política de privacidad y avisos de terceros, accesibles desde Inicio.
- Todo lo de la 0.9.1: autodesinstalación segura, entradas huérfanas, paleta de reciclaje, bienvenida con logo.

**Cómo reportar un fallo**
Abre Inicio › Si algo falla › «Abrir carpeta del registro de errores» y envía `errores.log`
junto con lo que estabas haciendo.
