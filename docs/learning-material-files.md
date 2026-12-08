# Anexos privados nos materiais

Estado de 08/12/2026: implementado e verificado localmente; sem publicação nem migração de produção nesta entrega. A funcionalidade permanece desativada por omissão.

## Utilização

O professor guarda um material, escolhe um ficheiro e envia o anexo. Os alunos com inscrição ativa no contexto da turma/disciplina podem descarregá-lo quando o material estiver publicado. O professor proprietário pode descarregar o seu rascunho. Outro docente, mesmo atribuído à mesma disciplina, não acede ao material privado do autor. Administradores não ganham acesso ao conteúdo por esse papel.

Primeira entrega: um anexo imutável por material. Para disponibilizar uma versão diferente do ficheiro, criar outro material e arquivar o anterior. O arquivo conserva os metadados e o ficheiro e continua a contar para a quota.

- PDF, DOCX, XLSX, PPTX, PNG, JPEG e WebP; não inclui os formatos antigos DOC/XLS/PPT, SVG, HTML, executáveis ou documentos com macros.
- Até 10 MiB por ficheiro (10 485 760 bytes) e 100 MiB por instituição (104 857 600 bytes), partilhados entre materiais e tarefas.
- Extensão, assinatura e, nos documentos Office, estrutura ZIP/XML são validadas no servidor. Há limites reais de expansão e leitura, DTD proibido e recusa de tipos VBA/macros/ActiveX/OLE. Esta validação não substitui um antivírus nem demonstra que um documento é isento de conteúdo malicioso.
- Os nomes de armazenamento são aleatórios; não existem ligações públicas nem tokens na URL. A descarga autenticada força anexo e usa `no-store` e `nosniff`.

## Consistência e autorização

A anexação usa versão do material e identificador da operação. A repetição confirmada com o mesmo identificador, nome, tamanho e SHA-256 devolve o resultado existente. A tentativa de substituir o anexo ou reutilizar a operação com outro conteúdo é recusada.

O contexto académico é novamente validado dentro da transação. A quota inclui ficheiros dos outros docentes da instituição e materiais arquivados; a reserva é serializada por instituição. A leitura de uso no MySQL é atual e bloqueante, evitando somar uma fotografia anterior à obtenção do bloqueio.

Uma falha antes da fase COMMIT remove o ficheiro preparado. Um resultado de COMMIT incerto preserva o ficheiro até reconciliação, evitando eliminar um anexo que possa já estar referenciado. O ecrã conserva a seleção e o identificador para confirmar o envio; impede trocar de conta, ano ou página enquanto houver um resultado incerto. A recarga total do navegador não conserva os bytes selecionados: consultar novamente o material permite verificar se o anexo ficou confirmado, sem autorizar substituições.

## Instalação

1. Aplicar a migração EF `20261208170147_LearningMaterialFiles` depois de uma cópia consistente SQL + ficheiros. Acrescenta seis colunas opcionais, preservando materiais anteriores.
2. Configurar `LearningFiles__Root` com caminho privado absoluto, fora da aplicação, `wwwroot` e outras raízes estáticas. Não utilizar links/junctions. Confirmar permissões efetivas do utilizador IIS e persistência após reinício e nova publicação.
3. Configurar o limite multipart do alojamento/proxy para pelo menos 11 MiB, mantendo a regra aplicacional de 10 MiB por ficheiro. Verificar os limites no destino real.
4. Ativar `LearningFiles__Enabled=true` apenas depois dessas verificações. A listagem informa `filesEnabled`; o site não oferece envio quando o servidor o tem desativado.
5. Ensaiar restauro conjunto de SQL + diretório privado, downloads autorizados e recusas com contas fictícias. O caminho privado e os segredos nunca pertencem ao repositório público.

## Reconciliação de ficheiros sem referência

Parar a API e garantir que nenhuma outra instância escreve no mesmo diretório. Com a configuração correta, executar o processo da API com `--reconcile-learning-files`. O comando não inicia HTTP: remove apenas nomes internos válidos, com mais de 24 horas, sem referência em nenhum material SQL, incluindo os arquivados. Ficheiros ainda ativos no mesmo processo são preservados. Se não for possível consultar a base, a operação falha e conserva os ficheiros. Não executar em paralelo com outra instância da API.

Não há eliminação de anexos na interface nem política automática de retenção nesta primeira versão. A libertação de quota e a evolução dos limites exigem uma política própria, conservando o histórico.

## Evidência e limites

- Testes HTTP: autorização, publicação, docente coatribuído, outra instituição, cancelamento da inscrição, repetição e falha de persistência com limpeza.
- Testes de armazenamento: nomes inseguros, formatos recusados, assinatura falsa, limite físico, documentos Office, XML com macro codificada e metadados ZIP falsos.
- MySQL temporário real: migração sobre material anterior, preservação de conteúdo, envio/descarga, limpeza de órfãos, quota de 100 MiB com dois docentes em simultâneo e arquivo sem libertação artificial de quota.
- Cliente/UI: renovação de sessão reabre o fluxo com o mesmo identificador, confirmação após resposta perdida, bloqueio de troca de conta e paginação.
- A aplicação ao TiDB e os limites/persistência no IIS continuam por verificar na publicação. Ecrãs MAUI continuam por implementar. Os anexos nas tarefas/entregas foram acrescentados na etapa descrita em [coursework-files.md](coursework-files.md).
