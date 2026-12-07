# Compilação Android na nuvem

Este ZIP contém o projeto 0.2 e o workflow manual GitHub Actions / GameCI v4.
Não é um APK e o build Unity ainda não foi executado.

## Publicar a partir do Termux
Use uma pasta nova para evitar misturar arquivos com outros projetos. Faça login no navegador
com `gh auth login` e, se necessário, autorize o escopo workflow com `gh auth refresh -h github.com -s workflow`.
Execute na pasta extraída que contém Assets, Packages e .github:

    git init -b main
    git add .
    git commit -m "Ilha Zero 0.2 - Android CI"
    gh repo create IlhaZero --private --source=. --remote=origin --push

Se git pedir identidade, configure seu nome e e-mail de commit antes de repetir o commit.
Se o nome IlhaZero já existir, não substitua outro projeto: escolha outro nome privado.

## Licença Unity
https://game.ci/docs/github/activation/
No repositório, em Settings > Secrets and variables > Actions, adicione os secrets
UNITY_EMAIL, UNITY_PASSWORD e UNITY_LICENSE (arquivo .ulf para licença Personal) ou
UNITY_SERIAL (licença profissional). Não envie credenciais em chats, commits ou issues.

## Compilar
Abra Actions > Compilar Ilha Zero Android > Run workflow. A execução consome a cota
de GitHub Actions da conta; não foi configurado disparo automático a cada push.
Quando o job concluir com sucesso, baixe Artifacts > IlhaZero-0.2-arm64 e extraia o APK.
O APK utiliza assinatura de desenvolvimento padrão do Unity.
Para revisar problemas, abra o job Android e veja os logs.
Os recursos de terceiros devem permanecer privados até confirmação das licenças.
