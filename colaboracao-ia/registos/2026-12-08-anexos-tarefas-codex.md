# Anexos nas tarefas e entregas — 08/12/2026

## Pedido

Após a primeira entrega local de anexos nos materiais (`0957d46`), o utilizador pediu continuar e aprovou um anexo no enunciado e um na resposta, substituível pelo aluno enquanto rascunho e fixo depois da entrega. Foi comunicada a decisão de usar uma quota conjunta de 100 MiB para materiais e tarefas.

## Implementação

Metadados opcionais nas duas entidades Coursework, guardas de escrita, migração, upload/download autenticado, substituição com controlo de versão e operação, entrega só com ficheiro e limpeza segura. Interfaces de projeção entre os módulos contabilizam a quota conjunta sem leitura direta de tabelas alheias. O reconciliador passa a preservar referências de ambos os módulos.

No site, o enunciado permite anexar antes de publicar; o rascunho da resposta permite enviar/substituir; o professor descarrega apenas respostas entregues. A disponibilidade vem do servidor. Seleção/envio bloqueia ações que descartariam a operação. O texto fica bloqueado durante o envio do anexo.

## Revisão e evidência

Revisão independente encontrou a possibilidade de editar texto durante um envio, perdendo a alteração na atualização ou impedindo a repetição. Corrigidos o textarea e os controlos de guardar/entregar por `fileActivity`. Revisão estática final sem outros bloqueadores concretos.

MySQL temporário: cenário final aprovado em `C:/PAP/artifacts/coursework-files-20261208/mysql-legacy-final/`. Preservou tarefa/resposta/entrega/feedback/versão de antes da migração; verificou substituição e repetição; quota conjunta concorrente com material de professor e resposta de aluno não excedeu 100 MiB.

Os testes do cliente e UI abrangem versão, identificador, rotas privadas, resultado incerto e bloqueio de entrega/navegação. Não foi feita publicação nem migração de produção. Ecrãs nativos e validação visual no navegador/alojamento continuam separados da evidência de testes.

## Continuidade

Ler `docs/coursework-files.md`. Preparar demonstração visual e publicação das funcionalidades prontas com validação do alojamento; depois avaliação configurável, mantendo manutenção, MAUI e offline como fases próprias. Não marcar essas áreas como implementadas por esta entrega.

Verificação final: 108 ApiClient, 74 Web, 4 domínio focados, 19 HTTP/armazenamento/regressão; API/Web Release sem erros ou avisos; modelo EF sem diferenças pendentes.
