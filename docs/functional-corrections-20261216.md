# Correções funcionais — 16 de dezembro de 2026

## Causas e soluções

- **Chat:** o TiDB publicado rejeitava `FOR SHARE` (erro 1235). O módulo escolhe bloqueios reais `FOR UPDATE` no TiDB e conserva os partilhados no MySQL. As permissões entre docentes da mesma instituição já estavam corretas, incluindo docentes sem turma atribuída; não foram alargadas. Os pedidos incertos conservam a chave idempotente e apresentam erros próprios de ligação, disponibilidade e limite de pedidos.
- **Turmas:** `2024/2027` não é um ano letivo válido. Mantém-se a exigência de anos consecutivos, com erro específico junto do campo e `errors.AcademicYear` na API. Criação válida e listagem têm regressão funcional.
- **Tarefas:** a criação dependia da lista de contextos reduzida pelos filtros. O formulário passa a carregar todos os contextos autorizados, com turma e disciplina separadas e obrigatórias. Os filtros predefinem valores e continuam independentes da criação. Mudar de turma limpa a disciplina anterior.
- **Estados vazios:** removidos apenas os blocos de mensagem e ações redundantes de Tarefas e Materiais. Os botões de criação dos cabeçalhos e as mensagens de outras páginas mantêm-se.
- **Fotografias:** anteriormente guardadas imediatamente, sem escolha de enquadramento, com limite de 2 MB. Agora há pré-visualização, recortar/ajustar, ampliação e posição horizontal/vertical, guardar/cancelar. Limite de 10 MiB para JPG/JPEG, PNG e WebP; normalização no servidor para WebP quadrado de 512 px, qualidade 90, correção de orientação EXIF e transparência. Mantêm-se a admissão global antes da leitura, os limites de memória, a troca atómica e o isolamento por conta.
- **Planificações:** o modelo tinha apenas texto. A criação aceita até cinco documentos, 10 MiB por ficheiro e 20 MiB no conjunto, reutilizando o armazenamento privado, validação de conteúdo, quota institucional de 100 MiB, limpeza e autorização existentes. Permite selecionar, ver nome/formato/tamanho, remover/substituir antes de guardar e descarregar posteriormente. Suporta PDF, DOCX, XLSX, PPTX, JPG/JPEG, PNG e WebP.

## Base de dados e alojamento

Migração EF `20261216010818_LessonPlanDocuments`: acrescenta somente `learning_lesson_plan.documents_json`, texto opcional. Sem alteração ou remoção de registos existentes. Metadados incluem nomes, formatos, tamanhos, hashes e chaves privadas; a API nunca expõe as chaves de armazenamento.

O modo explícito `LearningFiles:UseHostingPrivateFolder` resolve `../private/learning-files` fora da aplicação e da raiz pública; continuam as verificações de localização e reparse points. É a localização privada recomendada pelo [alojamento](https://help.monsterasp.net/websites/configuration/data-protection-keys). Desativado por omissão; ativação publicada e testes operacionais registados no relatório final. Não foram adicionadas dependências.

## Verificação local e revisão

- Web: 223 testes aprovados. ApiClient: 119 aprovados.
- API: execução inicial com 404 aprovados/21 ignorados e quatro falhas do ambiente Windows: o logger tentava escrever no Event Log protegido. A fábrica de testes de diagnóstico foi isolada desse recurso do sistema; os 18 testes de diagnóstico passaram na repetição. Nova execução integral/CI registada na evidência de publicação.
- Cobertura focada: fotografias 17 API + 9 Web; planificações/ficheiros 19 API + 24 Web; chat/turmas 15 API e 24 Web, além de MySQL descartável. Estes números sobrepõem-se às suites integrais.
- Duas revisões independentes cobriram fotografias/tarefas e chat/turmas/planificações/localização privada, sem problemas materiais identificados.
- A migração SQL foi inspecionada: apenas `ADD documents_json text NULL` e registo EF.

## Limites explícitos

- Formatos binários antigos DOC/XLS/PPT e ficheiros com macros não são aceites; usar os formatos Office modernos indicados no seletor.
- Os documentos são descarregados para consulta no visualizador do utilizador; não há editor/visualizador Office incorporado. A substituição após criar a planificação não faz parte deste percurso de nova planificação.
- Fotografias têm limites de dimensões/descodificação além dos 10 MiB para proteger o servidor de 256 MB; imagens animadas e ficheiros corrompidos são recusados.
- Os bloqueios TiDB serializam escritas de conversas dentro da instituição; não se ativaram funções de bloqueio sem efeito.
- Os avisos NuGet NU1902/NU1903 de pacotes de identidade/criptografia já existiam e permanecem fora destas alterações.
- Testes MySQL optativos não executados devem ser distinguidos dos testes SQLite e das verificações no TiDB publicado.

## Publicação e testes reais

Em preparação; não considerar este documento prova de conclusão em produção sem a evidência operacional e o relatório final da publicação.
