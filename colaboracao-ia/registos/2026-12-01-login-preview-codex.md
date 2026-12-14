# Correção da comunicação no login local — 01/12/2026

## Causa confirmada

A pré-visualização do modelo 5 era servida por `python -m http.server` na porta
57643 e chamava diretamente a API publicada. O preflight OPTIONS para
`/api/v1/identity/login`, com Origin `http://127.0.0.1:57643`, recebeu 204 sem
Access-Control-Allow-Origin. Essa origem não está autorizada pela API; o
navegador não podia completar o pedido de autenticação.

## Alterações

- `scripts/preview_web.py`: servidor exclusivamente loopback, origem/Host
  restritos, API HTTPS fixa, sem registo de pedidos/credenciais ou redirects.
- Configuração e arranque Development substituídos apenas nas respostas locais;
  o cliente publicado continua a exigir HTTPS fora de Development.
- `docs/local-preview.md`: execução e limites. Sem alterações da API, CORS
  publicado, dados de contas ou base de dados.

## Verificação

- Seis testes Python aprovados, incluindo rejeição de origem/Host externos,
  configuração local, arranque Development e preservação de 401/Authorization.
- Pedido real através do servidor local recebeu 401 da API publicada para uma
  conta deliberadamente inexistente. Nenhuma conta criada ou alterada.
- No navegador integrado, o mesmo percurso apresentou «E-mail ou palavra-passe
  inválidos. Tenta novamente.», em vez da falha de comunicação; sem erros de
  consola. Isto prova comunicação real, não entrada bem-sucedida numa conta.
- O utilizador deve voltar a entrar com as suas credenciais. Não foi utilizada
  nem solicitada a palavra-passe real. Suporte em tempo real não validado.

O processo local precisa de continuar em execução. Esta correção não exige
publicar novamente o site ou alargar o CORS do alojamento.
