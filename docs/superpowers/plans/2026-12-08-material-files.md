# Ficheiros privados nos materiais — plano de implementação

**Objetivo:** permitir anexar e descarregar ficheiros nos materiais existentes, mantendo o acesso por instituição, turma, disciplina e publicação.

**Arquitetura:** conservar a API única e a organização Learning. Metadados na entidade existente, ficheiros em diretório privado fora da raiz pública; downloads autenticados através da API. Primeira entrega com um anexo imutável por material: para disponibilizar outra versão, criar outro material e arquivar o anterior, preservando o histórico.

**Tecnologias:** .NET 10, EF Core, MySQL/TiDB, Blazor WebAssembly. Sem dependências novas.

**Especificação:** autorização do utilizador em 08/12/2026: PDF, Word, Excel, PowerPoint e imagens; máximo de 10 MiB por ficheiro e 100 MiB por instituição. Formatos iniciais sem macros: PDF, DOCX, XLSX, PPTX, PNG, JPEG e WebP. As extensões antigas DOC/XLS/PPT não são aceites nesta primeira entrega.

## Restrições e decisões

- Prioridade ao site; contratos HTTP partilhados com MAUI, sem alegar novos ecrãs nativos.
- Professor proprietário com atribuição ativa envia; aluno com inscrição ativa apenas descarrega materiais publicados. Sem acesso administrativo automático ao conteúdo pedagógico.
- Validação de assinatura e estrutura do ficheiro no servidor; nomes sem caminhos, SVG/HTML/executáveis/macros recusados. Download forçado, sem URLs públicas nem tokens na URL.
- Quota conta todos os anexos persistidos, incluindo materiais arquivados e de outros professores da instituição. Reserva serializada por instituição dentro da transação.
- Repetir uma operação confirmada com o mesmo identificador e conteúdo não duplica o ficheiro; conflito de versão ou conteúdo exige revisão.
- Feature desativada por omissão: publicação depende de configurar armazenamento privado e verificar persistência/limites no alojamento. Não aplicar migrações de produção nesta implementação.

## Riscos a verificar

1. Outra instituição, outro docente ou aluno sem vínculo não pode descarregar nem enviar.
2. Material em rascunho, arquivado ou com vínculo revogado não fica acessível ao aluno.
3. Nome/extensão/MIME falsos, ficheiro vazio, limite excedido, ZIP com macros e expansão excessiva são recusados.
4. Dois professores não ultrapassam a quota em envios concorrentes; arquivo não liberta quota artificialmente.
5. Troca de conta e resposta incerta não associam o ficheiro à conta errada nem repetem a gravação.

## Tarefas

- [x] Teste HTTP inicialmente vermelho: enviar/descarregar PDF e recusar rascunho/outro professor/outra instituição.
- [x] Domínio: metadados opcionais, anexação com versão, identificador e integridade; guardas EF e migração.
- [x] Armazenamento privado: validação, limites, nomes aleatórios e proteção contra caminhos/links; testes de formatos e tamanho.
- [x] Serviço/API: autorização, quota transacional, multipart e download autenticado; testes focados de quota, repetição e revogação.
- [x] Cliente HTTP e ecrã Materiais: selecionar/enviar, apresentar nome/tamanho e descarregar; guardar estado de envio incerto e proteger troca de conta.
- [x] Compilar API/Web, executar testes pertinentes, rever diferenças e documentar limites de alojamento/limpeza e estado real de publicação.

## Sequência restante autorizada

Depois desta entrega: anexos nas tarefas/entregas, avaliação configurável, módulo de manutenção, áreas móveis e offline protegido, cada qual com especificação própria. Primeiro validar a publicação de Chat/Tarefas/Contas já existentes; alterações de produção conservam cópia de segurança e verificação do destino.
