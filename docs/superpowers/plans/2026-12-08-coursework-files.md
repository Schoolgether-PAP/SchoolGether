# Anexos nas tarefas e entregas — plano

**Objetivo:** um anexo no enunciado e um na resposta; o aluno substitui o ficheiro enquanto rascunho, e a entrega final fixa texto e anexo.

**Especificação aprovada:** resposta do utilizador em 08/12/2026 à pergunta sobre anexos de tarefas; formatos e limites da primeira entrega mantidos. Decisão de implementação comunicada: 100 MiB por instituição partilhados entre materiais, enunciados e respostas. Não inclui suporte.

**Arquitetura:** conservar módulos Learning/Coursework e armazenamento privado existente. Interfaces de projeção de uso/referências entre módulos, sem leitura direta de tabelas alheias. Metadados opcionais nas duas entidades Coursework e migração EF preservando tarefas/entregas anteriores.

## Regras

- Professor proprietário anexa/substitui enunciado antes de publicar; depois de publicado o anexo fica fixo.
- Aluno com inscrição ativa guarda o rascunho antes de anexar. Pode substituir antes de entregar; depois a API recusa alterações, inclusive pedidos concorrentes.
- O professor vê anexos das respostas apenas depois da entrega; cada aluno vê apenas o seu. Outros professores, instituições e administradores sem contexto não têm acesso.
- Entrega só com ficheiro é válida. Guardar um rascunho vazio continua permitido; entregar sem texto nem ficheiro continua recusado.
- 10 MiB por ficheiro; quota conjunta 100 MiB com reservas serializadas e leitura atual. Arquivo mantém utilização; substituição usa diferença de tamanho e remove o ficheiro anterior só após confirmação da transação.
- Mesma operação/conteúdo confirma sem repetir; uma tentativa antiga não pode restaurar um ficheiro substituído depois.
- Downloads sem URL pública ou token na URL. Validações existentes de assinatura/ZIP/XML reutilizadas.
- Recuperar resultado incerto, impedir perda por navegação/troca de conta e preservar ficheiros no COMMIT incerto. Reconciliação offline consulta referências dos dois módulos.
- Sem publicação/migração de produção nesta implementação; flag e validação de alojamento permanecem.

## Tarefas

- [x] Teste HTTP vermelho: anexo no enunciado, substituição de rascunho, entrega só com ficheiro, privacidade antes/depois da entrega e recusa após entrega.
- [x] Domínio, contratos e guardas EF para metadados; migração.
- [x] Interfaces de uso/referências e quota conjunta; serviços/APIs de anexação e download; limpeza segura de substituições.
- [x] Cliente e ecrã adaptados a enunciado, rascunho e entregas do professor; estado incerto e bloqueios.
- [x] Testes focados cliente/UI/domínio e HTTP; MySQL temporário para migração, concorrência e quota entre módulos; revisão independente e registo.
