# Producción: vistas previas de Virtuosa, 08/12/2026

- PR #41 fusionado en main: ec1a42dc439d7744563999121286f1d56258c814. Árbol idéntico al candidato 30e16fd25959078c9a6f65a0651751c56c1619f4.
- Imagen activada: sha256:4e89105d8a23003563f883362898b031bbd6090dc966d18546e96608c4320fa4.
- Imagen anterior conservada: sha256:703cea27d12ac62b78bc37fd8fb37fb7608d2f065813456652d5e133723ff49d (v1.5.2).
- Activación: 09/12/2026 02:22:19 UTC, 08/12/2026 20:22:19 Guatemala.

## Evidencia

Compilación local sin errores/advertencias y 68 pruebas del área aprobadas. Imagen Docker Release construida; arranque aislado sin red ni montajes productivos, con SQLite sintética. El HTML inicial de /catalogo devolvió 200, metadatos de Virtuosa y ausencia de favicon administrativo.

Respaldo consistente con la aplicación detenida: directorio completo de datos (SQLite, fotografías, comprobantes y claves). Archivo comprimido verificado con gzip, listado tar y SHA-256; configuración privada preservada fuera de Git. Registro operativo privado: /opt/resellmanager/social-deployment-Gq0XvM. Sin nuevas migraciones ni cambios de Dockerfile, Caddy o Compose; sus ajustes locales se conservaron. Se recreó únicamente la aplicación. Imagen anterior etiquetada para rollback, sin ensayo de restore.

Health productivo OK. Consultas anónimas con agente WhatsApp comprobaron portada / y /?v=20261208, título, canonical, logo y único favicon Virtuosa. Una ficha pública real /producto/147 devolvió nombre, canonical y URL de imagen propia; ambas imágenes respondieron 200 con tipo image. /login conservó un único favicon ResellManager. Resultados detallados sin secretos en public-verification.json del registro operativo.

Pendiente: aceptación de la tarjeta dentro de WhatsApp y refresco de caché. Las verificaciones HTTP no certifican que WhatsApp haya invalidado una vista previa anterior. No se afirma QA físico de mensajería ni rollback completo.
