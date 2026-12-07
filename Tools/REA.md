# REA — análise complementar autorizada

Fonte oficial: https://github.com/morluto/rea e https://rea.tools
A REA conecta agentes a ferramentas locais; não converte automaticamente um APK
em um projeto Unity nem recupera código de servidor que não esteja no cliente.

Em um computador com Node.js, a partir de uma pasta confiável fora dos projetos:

```sh
npx rea-agents setup
```

Selecione Codex, confira o plano de instalação e reinicie o agente. Instale
um provedor de análise nativa compatível (por exemplo Ghidra) conforme o guia
da REA. O projeto entregue não inclui a REA e não pressupõe que ela esteja
disponível no Termux.

Prompt sugerido ao Codex:
"Analise localmente os APKs fornecidos e este projeto Ilha Zero Unity.
Faça análise estática e produza evidências reproduzíveis. Não execute código
desconhecido nem contate serviços externos do jogo. Use REA para análise
de componentes autorizados. Se o APK antigo não tiver libil2cpp.so, relate
o bloqueio; não invente resultados. Separe a especificação de comportamento
da implementação. Escreva código independente para movimentação, câmera,
inventário, IA e regras de partida, usando apenas recursos licenciados.
Não copie código proprietário, não interfira em serviços online, não contorne
proteções, não modifique o APK original. Execute testes e build Android ARM64
do projeto próprio e registre as limitações."

Para análise dos assets Unity, ferramentas como AssetRipper podem ser usadas
localmente quando você tiver autorização. Para decompilação IL2CPP, é necessário
o binário nativo correspondente aos metadados. Um APK completo é indispensável
para confirmar a estrutura ausente na amostra atual.
