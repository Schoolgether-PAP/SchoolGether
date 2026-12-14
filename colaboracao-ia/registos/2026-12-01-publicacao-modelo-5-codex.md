# Publicação Web do modelo 5 — 01/12/2026

## Problema confirmado

«Visitar site» no README apontava corretamente para o GitHub Pages, mas esse
endereço continuava a servir sourceCommit `8309e21596979546c860407f6d86bd7564328468`.
O código mais recente estava no ramo de desenvolvimento; os artefactos públicos
permaneciam em `19c2e69`. Não era um problema de credenciais ou redirecionamento.

## Publicação

- Código: `20319c72ed8dee2a84fe0e6008546c4c7d91b811`.
- CI: https://github.com/Schoolgether-PAP/SchoolGether/actions/runs/46764785784,
  concluído com sucesso. Revisão independente do diff 1483129..20319c7 sem
  bloqueadores importantes/críticos.
- Pacote produzido por Publish-Web.ps1 com base `/SchoolGether/`, aplicação em
  `/SchoolGether/app/` e API HTTPS. Sem overrides de Development/proxy local.
- Cópia isolada de gh-pages; substituídos apenas os ficheiros públicos,
  preservando .git/.gitattributes e a história. Sem ficheiros privados no pacote.
- Artefactos publicados: `c79af97bed9dce3201b62471d7599413b8d36f3d`, sem force push.
- Pages: https://github.com/Schoolgether-PAP/SchoolGether/actions/runs/46765891118,
  concluído com sucesso.

## Verificação

- Manifesto público confirma o SHA acima.
- Test-PublicDeployment passou: bordas dos planos, ausência da mensagem antiga,
  base da aplicação, adesão e health/ready 200.
- wide-layout.css, brand-palette.css, login-layout.css e PNG transparente: 200.
- SHA-256 do SchoolGether.Web WASM online coincide com o ficheiro do pacote.
- CORS da API permite `https://schoolgether-pap.github.io`.
- Início e navegação para o login novo abertos no navegador integrado no domínio
  público. Nenhuma conta real alterada ou criada nesta publicação.

API e TiDB conservados. Não foram publicadas migrações nem alteradas permissões.
Artefactos operacionais locais: C:/PAP/artifacts/web-release-20261201/.

## Colaboração

PR #24 foi integrado com head 1483129, antes dos ajustes de tema/layout/login.
As alterações posteriores já estavam no remoto, mas deixaram de pertencer a um
PR aberto. Criado PR #25 para integrar esses ajustes e os registos:
https://github.com/Schoolgether-PAP/SchoolGether/pull/25.

O botão «Visitar site» mantém o mesmo URL. Publicar gh-pages é uma etapa
operacional separada de fazer push ou merge dos fontes.
