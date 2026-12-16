# 2026-12-14 — Publicação online

- Ferramenta: Codex; identidade Git existente do utilizador preservada.
- Pedido: «publique online». Autorização adicional explícita para cópia privada e cifrada de API/configuração/SQL/ficheiros no diretório operacional local.
- Fontes publicados:09f9d56ee6241fb963ba1b4e64eb50d70ab72e9a, PR29 integrado, CI aprovado.
- Estado: API, migrações e site publicados e verificados por HTTP/binários; sem inspeção visual de navegador.

## Preparação, preservação e instalação

Arquitetura inprocess/win-x86 confirmada na cópia da API atual. Pacotes Web/API gerados em Release; o primeiro pacote autocontido incluía runtime10.0.12, pelo que foi refeito com10.0.13 já em cache antes de qualquer transferência. Sem alteração de dependências dos fontes. Configuração operacional e certificados preservados, sem segredos no repositório/pacote público.

A revisão automática rejeitou a recolha inicial por não considerar explícita a cópia de dados/configuração de produção para o disco local; nenhuma alteração online nessa tentativa. O utilizador autorizou então essa cópia privada cifrada. API/configuração e SQL foram guardados com DPAPI CurrentUser e integridade SHA-256 verificada após decifração. A API foi parada para a exportação consistente TiDB sem SAVEPOINT; migração EF aplicada pelo acesso operacional. As contagens de instituição/conta mantiveram-se2/7. Não foram criadas contas, turmas, tarefas ou mensagens para verificação. As cinco migrações são aditivas. Cópias temporárias em claro removidas após a instalação; rollback pode extrair o arquivo cifrado verificado.

Revisão operacional independente não encontrou bloqueador nas cinco migrações/helper. Foram acrescentadas guardas locais de manutenção e backup verificado em Migrate/Deploy. API transferida, manutenção terminada e health/readiness200 antes do push da Web. Pages avançou ee5490b→2740ef84626806c136b1eedfe9285aaef9bbcec2 sem force push. Job Pages49256786462 concluído com sucesso.

## Verificação observada

- Test-PublicDeployment passou para09f9d56: manifesto, recursos da página pública/adesão, base e API200.
- Administrador/professor/aluno técnicos existentes: login, leitura, recusa global403 e logout; professor/aluno leram sete endpoints novos, incluindo metadados de pesquisa. Reutilização dos refresh tokens revogados recebeu401 nos três perfis.
- Origem pública CORS confirmada.
- Cinco recursos públicos coincidem byte a byte por SHA-256: WASM SchoolGether.Web, CSS scoped, professional-panels.css, workspace-search.js, chat.js.
- As verificações locais/CI dos fontes constam do registo de envio e do PR29. Não repetidas as808 provas locais nesta etapa operacional, além da compilação dos pacotes.
- Não foi feita automação/inspeção visual do navegador, bloqueada anteriormente; HTTP/binários não provam fidelidade visual, tema ou comportamento interativo.

Evidências/helpers/manifestos privados: C:/PAP/artifacts/online-release-20261214. Nenhum segredo, token, dado individual ou backup incluído neste registo público.

## Limitações e próximo passo

Support e LearningFiles continuam desativados; a publicação de código/esquema não ativa armazenamento de anexos. Falta validar caminho privado fora da aplicação, permissões IIS, limites, persistência e restauro no destino antes de ativar. Fixture e dados de demonstração locais não foram importados. Gravação automática, agendamento e rubricas do editor ilustrado continuam pendentes de implementação.

Codex: preparar a validação do armazenamento privado de anexos como próxima etapa; inspeção visual quando o acesso estiver disponível. Site/API já publicados nos endereços registados em docs/deployment.md.
