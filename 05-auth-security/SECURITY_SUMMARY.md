# Resumen de Seguridad y Depuración — Proyecto Capstone SafeVault

Este documento resume las vulnerabilidades identificadas durante la auditoría y depuración de **SafeVault**, las correcciones implementadas y cómo la asistencia de IA (Copilot) apoyó cada fase del proyecto Capstone.

---

## 1. Vulnerabilidades identificadas y correcciones aplicadas

### 1.1 Inyección de SQL (SQL Injection)
- **Riesgo identificado:** En implementaciones iniciales o ingenuas, las consultas de búsqueda, registro o inicio de sesión suelen construir el comando SQL mediante concatenación directa de entradas del usuario (por ejemplo, `"SELECT * FROM Users WHERE Username = '" + username + "'"`), permitiendo payloads como `' OR '1'='1` o `'; DROP TABLE Users;--` para evadir autenticación o destruir tablas.
- **Corrección aplicada:**
  1. **Consultas parametrizadas obligatorias:** En [`SafeVaultRepository.cs`](./SafeVault.API/Data/SafeVaultRepository.cs), todas las operaciones contra SQLite (`CreateUserAsync`, `GetUserByUsernameAsync`, `GetUserByEmailAsync`, `SearchUsersByUsernameAsync`, `UpdateUserRoleAsync`, `CreateVaultItemAsync`, `DeleteVaultItemAsync`) utilizan parámetros tipados (`cmd.Parameters.AddWithValue("@param", value)`).
  2. **Escape seguro en búsquedas `LIKE`:** `SearchUsersByUsernameAsync` escapa comodines (`\`, `%`, `_`) usando `ESCAPE '\'` junto con un parámetro `@pattern`.
  3. **Validación estricta previa (defensa en profundidad):** [`InputSanitizer.cs`](./SafeVault.API/Services/InputSanitizer.cs) aplica lista blanca (`^[a-zA-Z0-9._-]{3,50}$`) para nombres de usuario y detecta patrones SQLi antes de llegar a la base de datos.

### 1.2 Cross-Site Scripting (XSS)
- **Riesgo identificado:** El ingreso de etiquetas `<script>`, manejadores de eventos (`onerror=`, `onload=`) o esquemas `javascript:` en formularios (`/submit`) o en elementos de la bóveda (`/api/vault`) podía almacenarse o reflejarse sin sanitización, y renderizarse en el navegador con `innerHTML`.
- **Corrección aplicada:**
  1. **Detección y rechazo de payloads XSS:** `InputSanitizer.ContainsXssPayload` (aplicado sobre el texto original y su versión decodificada con `WebUtility.HtmlDecode`) bloquea scripts, `iframe`, `svg`, `javascript:` y atributos `on*=` devolviendo `400 Bad Request`.
  2. **Codificación HTML en salida y almacenamiento de texto:** `InputSanitizer.SanitizeForHtmlOutput` utiliza `HtmlEncoder.Default.Encode` para neutralizar caracteres especiales (`<`, `>`, `&`, `"`).
  3. **Cabeceras de seguridad HTTP:** [`SecurityHeadersMiddleware.cs`](./SafeVault.API/Middleware/SecurityHeadersMiddleware.cs) añade `Content-Security-Policy` (`script-src 'self'`), `X-Content-Type-Options: nosniff` y `X-Frame-Options: DENY`.
  4. **DOM seguro en frontend:** [`app.js`](./SafeVault.API/wwwroot/app.js) renderiza las respuestas únicamente mediante `textContent`, evitando `innerHTML`.

### 1.3 Autenticación débil, exposición de credenciales y fallos de autorización (RBAC / IDOR)
- **Riesgo identificado:** Almacenamiento de contraseñas sin hash robusto, rutas administrativas accesibles sin verificación de rol o acceso cruzado entre usuarios a ítems de la bóveda (IDOR).
- **Corrección aplicada:**
  1. **Hashing con BCrypt:** [`PasswordService.cs`](./SafeVault.API/Services/PasswordService.cs) genera hashes con salt único por usuario (`BCrypt.Net.BCrypt.HashPassword`, factor de trabajo 11) y valida mediante `BCrypt.Net.BCrypt.Verify`.
  2. **Tokens JWT firmados:** [`JwtTokenService.cs`](./SafeVault.API/Services/JwtTokenService.cs) emite tokens HMAC-SHA256 con claims de identidad (`NameIdentifier`, `Name`, `Email`) y rol (`ClaimTypes.Role`).
  3. **Control de acceso basado en roles (RBAC):** [`AdminController.cs`](./SafeVault.API/Controllers/AdminController.cs) exige `[Authorize(Roles = "admin")]`, devolviendo `401 Unauthorized` sin token y `403 Forbidden` a usuarios con rol `user`. Además, `POST /api/auth/register` asigna siempre el rol `user` ignorando cualquier escalada desde el cliente.
  4. **Protección anti-IDOR:** [`VaultController.cs`](./SafeVault.API/Controllers/VaultController.cs) verifica que `existing.UserId == currentUserId` antes de eliminar registros en `/api/vault/{id}`, devolviendo `403 Forbid()` si otro usuario intenta acceder.

---

## 2. Cómo ayudó la IA (Copilot) en el proceso de desarrollo y depuración

1. **Actividad 1 (Código seguro e inyección SQL):** Asistió en el diseño de las expresiones regulares de lista blanca en `InputSanitizer.cs`, la configuración del esquema [`database.sql`](./database.sql) y la estructura inicial de [`TestInputValidation.cs`](./SafeVault.Tests/Tests/TestInputValidation.cs) con NUnit.
2. **Actividad 2 (Autenticación y RBAC):** Aceleró la integración de `BCrypt.Net-Next`, la configuración de `JwtBearerOptions` en [`Program.cs`](./SafeVault.API/Program.cs) y la separación de políticas por rol entre `VaultController` (`admin,user`) y `AdminController` (`admin`).
3. **Actividad 3 (Depuración y pruebas de ataque):** Ayudó a identificar vectores de evasión (como payloads HTML-encoded en XSS y comodines sin escapar en búsquedas `LIKE`), a reforzar las cabeceras CSP separando el JavaScript en [`app.js`](./SafeVault.API/wwwroot/app.js) y a construir la batería de pruebas de integración NUnit con `WebApplicationFactory<Program>` que verifica SQLi, XSS, RBAC e IDOR.
