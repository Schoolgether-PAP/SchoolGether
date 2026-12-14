# Continuação do site — avaliação e contas

Pedido: continuar o desenvolvimento das funcionalidades aprovadas.

Concluída a verificação automatizada da avaliação configurável já implementada: nove testes de domínio, 31 de ApiClient/IdentitySession, 76 Web e um percurso HTTP aprovados. Acrescentado ao percurso HTTP o ciclo completo por menções, incluindo rejeição de menção inexistente/nota numérica e consulta da avaliação pelo aluno sem alterar a entrega.

O HTTP 400 anteriormente registado em Adicionar conta não se repetiu no percurso manual atual. Foi identificada uma diferença concreta face ao login principal: o menu dependia de `onchange`. Passou a atualizar ambos os campos em `oninput`, a bloquear edição durante a operação e a respeitar os mesmos limites de comprimento. Dois testes com eventos reais do componente falharam antes da mudança e passaram depois; verificam credenciais antes de perder foco, sucesso/recusa e limpeza da palavra-passe. Não se atribui retroativamente o HTTP 400 anterior a uma causa que não foi reproduzida.

Revisão independente de domínio/aplicação/API/persistência/migração/cliente/interface de avaliação e alteração do menu sem bloqueadores. O revisor não executou testes nem migrações; a evidência de execução pertence a esta sessão. Estilos profissionais não fizeram parte dessa revisão.

Web Release compilada e preparada em `C:/PAP/artifacts/site-continuation-20261211`. Sem commit, push, publicação ou alteração da base online. Documentação funcional: `docs/coursework-assessment.md`.

Verificação na compilação Release no navegador: professor corrigiu avaliação de zero para 16,5, guardou feedback, adicionou conta de aluno com Enter e o aluno consultou resultado e comentário. Entrega e anexo mantidos. Demonstração em http://127.0.0.1:63458/app/?view=area; prova em `C:/PAP/artifacts/site-continuation-20261211/aluno-avaliacao-confirmada.png`. O percurso por menções foi exercitado pela API; não foi repetido manualmente. A verificação móvel e a instalação no alojamento real continuam separadas.
