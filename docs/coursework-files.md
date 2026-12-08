# Ficheiros nos enunciados e nas respostas

Implementação local verificada em 08/12/2026. Não foi publicada nem aplicada à base online. Depende da configuração privada e da ativação descritas em [learning-material-files.md](learning-material-files.md).

## Funcionamento aprovado

O professor pode enviar ou substituir um anexo no enunciado enquanto a tarefa for rascunho. Depois de publicada, esse ficheiro fica fixo. Os alunos com inscrição ativa no contexto podem descarregar o enunciado publicado.

O aluno guarda uma resposta em rascunho, mesmo vazia, e pode anexar/substituir um ficheiro. A entrega final aceita texto, ficheiro ou ambos. Depois de entregue, texto e ficheiro ficam fixos; o professor pode consultar a entrega e escrever feedback, sem modificar o conteúdo enviado. Não se pode entregar uma resposta sem texto nem ficheiro.

Cada aluno acede apenas ao seu anexo. O professor proprietário só vê e descarrega anexos de respostas entregues; os rascunhos não são apresentados na lista docente nem descarregáveis pelo professor. Outros docentes, instituições ou administradores não ganham esse acesso por conhecerem um ID.

## Limites e preservação

Formatos PDF, DOCX, XLSX, PPTX, PNG, JPEG e WebP, com as mesmas validações de assinatura, ZIP/XML e limites de expansão. Máximo de 10 MiB por ficheiro. Os 100 MiB por instituição são partilhados entre materiais, enunciados e respostas; o suporte fica separado. Os módulos consultam o uso uns dos outros através de interfaces próprias, sem aceder diretamente às tabelas alheias.

Arquivo de tarefas/materiais conserva ficheiros e quota. Uma substituição de rascunho conta a diferença de tamanho e remove o ficheiro antigo apenas depois da confirmação do COMMIT. Se o ficheiro antigo ainda estiver aberto ou a remoção falhar, fica para reconciliação offline. Falha antes do COMMIT limpa o ficheiro novo; resultado incerto preserva-o. A reconciliação consulta também as referências dos enunciados e das respostas.

Identificador da operação, nome, tamanho e SHA-256 permitem confirmar uma repetição sem voltar a aplicar a mudança. Um pedido antigo, com versão desatualizada, não pode restaurar o ficheiro que já foi substituído por outra operação.

No site, seleção/envio incerto bloqueia a troca de conta, saída e ações que descartariam o estado. Durante o envio do anexo da resposta, o texto fica bloqueado para não ser sobrescrito pela atualização confirmada. A recarga total não conserva os bytes selecionados: consultar o rascunho atual permite rever o ficheiro confirmado antes de iniciar outra operação.

## API e base de dados

- `POST/GET /api/v1/coursework/{id}/file`: enunciado.
- `POST/GET /api/v1/coursework/{id}/submission/file`: anexo da própria resposta.
- `GET /api/v1/coursework/{id}/submissions/{studentId}/file`: descarga autorizada de uma resposta.
- Multipart: `clientId`, `rowVersion`, `file`. Limite de corpo 11 MiB e limite efetivo do ficheiro 10 MiB.
- Migração `20261208201107_CourseworkFiles`: seis colunas opcionais em cada uma das duas tabelas, preservando texto, entrega, feedback e versões anteriores.
- Downloads autenticados, com anexo forçado, `no-store` e `nosniff`; nunca há tokens na URL.

Aplicar primeiro migrações/API/configuração privada e só depois o site, com cópia/restauro conjunto SQL + ficheiros. Verificar no IIS/TiDB reais a persistência e os limites; não confundir testes locais MySQL com essa instalação. Não há novos ecrãs MAUI nesta etapa.

## Verificação

Testes de domínio cobrem substituição, versão antiga, entrega só com ficheiro e bloqueio após publicação/entrega. HTTP verifica o percurso e a privacidade do rascunho. O cenário MySQL temporário preserva uma tarefa e resposta anteriores à migração, testa feedback/versões preservados, repetição, substituição e quota conjunta com um material docente e uma resposta de aluno em simultâneo. Testes cliente/UI cobrem rotas privadas, versão/identificador e confirmação após perda da resposta, além do bloqueio de entrega/navegação durante o envio.
