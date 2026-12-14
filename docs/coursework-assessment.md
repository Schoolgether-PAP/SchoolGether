# Avaliação das tarefas

Implementação Web/API verificada localmente em 11/12/2026. A publicação e a migração da base online continuam pendentes de autorização.

## Utilização

No rascunho de uma tarefa, o professor escolhe apenas feedback, uma escala numérica ou uma escala por menções. A escala fica fixa ao publicar. As tarefas anteriores continuam a aceitar apenas feedback.

Uma escala numérica tem nome, mínimo, máximo e zero a duas casas decimais. Os limites devem estar entre -1 000 000 e 1 000 000. Uma classificação de zero é válida; valores com precisão excessiva são rejeitados sem arredondamento. Uma escala por menções tem entre duas e vinte opções distintas, na ordem definida pelo professor.

O professor proprietário avalia respostas entregues e pode guardar classificação, comentário ou ambos. O aluno consulta imediatamente a sua própria avaliação. A avaliação pode ser corrigida sem alterar o texto, ficheiro ou data da entrega. Retirar uma classificação existente exige confirmação; remover toda a avaliação é uma ação separada, também confirmada.

## Proteções

Todas as operações validam instituição, perfil e contexto académico na API. Administradores e outros docentes não recebem acesso às respostas por conhecerem identificadores. As versões dos registos impedem uma gravação antiga de sobrescrever uma correção posterior. O endpoint anterior de feedback conserva a classificação existente.

Um envio sem confirmação conserva o pedido até consultar o resultado guardado. Conflitos mantêm os campos editados para revisão. A troca de conta e a navegação respeitam alterações por guardar e operações pendentes.

## API e migração

- `GET /api/v1/coursework/{id}`: tarefa com escala.
- `PUT /api/v1/coursework/{id}/assessment-scale`: configuração do rascunho.
- `GET/PUT /api/v1/coursework/{id}/submissions/{studentId}/assessment`: consulta docente e avaliação.
- `POST /api/v1/coursework/{id}/submissions/{studentId}/assessment/remove`: remoção explícita.
- `GET /api/v1/coursework/{id}/submission`: resposta e avaliação do próprio aluno.
- Migração aditiva `20261208214156_CourseworkAssessment`: configuração na tarefa, classificação numérica e menção na resposta. Preserva dados existentes.

## Evidência e limites

Em 11/12: 76 testes Web, 31 testes selecionados de ApiClient/IdentitySession, nove de domínio de avaliação e um percurso HTTP completo aprovados. O percurso HTTP cobre zero, precisão, menções válidas e inválidas, entrega obrigatória, isolamento, versões, remoção e feedback de clientes anteriores. A compilação Web Release foi publicada para uma pasta local de demonstração.

A evidência anterior de migração em MySQL temporário está em `C:/PAP/artifacts/assessment-mysql.log`: um teste aprovado e instância temporária removida. Não foi repetida nesta continuação porque o esquema e a persistência não foram alterados. Isso não substitui a verificação de instalação no alojamento real. Não foram criados ecrãs MAUI nesta etapa.
