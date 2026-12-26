# clinical-blood-collection

**Status:** escopo absorvido por [blood-driver](../concluidas/blood-driver.md) em 22/12/2026. Esta página preserva o identificador citado em documentos anteriores; não representa uma segunda implementação da coleta.

O usuário forneceu a sequência completa para a coleta manual em primeira pessoa, incluindo postura, câmera, seringa, mouse, IK, aspiração visual e cancelamento. Esses requisitos, checklists e validações estão centralizados em `blood-driver`.

`blood-driver` também persiste o estado mínimo de amostra vinculado à visita para que [clinical-lab-delivery](clinical-lab-delivery.md) possa consumir uma coleta válida. Entrega, processamento, diagnóstico e tratamento permanecem fora de `blood-driver`.
