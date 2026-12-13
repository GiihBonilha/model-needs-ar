# RE4AI - AR (model-needs-ar)

App Unity Android de Realidade Aumentada (AR Foundation / ARCore 5.2.2) com Firebase (Firestore/Analytics). Assets grandes via Git LFS.

## Ambiente

- Unity **2022.3.62f3**: `C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe`
  - Sempre use o caminho completo; o PATH não é confiável.
- Módulo Android instalado (`Data\PlaybackEngines\AndroidPlayer`).
- O Editor da Unity precisa estar **fechado** com este projeto para rodar a CLI. Se o `build.ps1` sair com código 11 (projeto aberto), peça para fechar a Unity.

## Compilar / checar erros

Script na raiz: `build.ps1` (chama `Assets/Editor/BuildScript.cs` via `-executeMethod`).

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1              # só checa compilação dos scripts
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Mode apk    # gera APK em Builds\Android\
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Mode apk -Development -Output Builds\Android\teste.apk
```

- Rode em background (timeout longo): a primeira execução, ou uma após muitas mudanças, reimporta assets e pode levar vários minutos. O build do APK leva mais.
- Código de saída 0 = OK. Qualquer outro = falha.
- Log completo: `Logs\build-check.log` ou `Logs\build-apk.log` (a pasta `Logs/` é ignorada pelo git).

## Lendo erros no log

O `build.ps1` imprime um resumo no final. Para investigar no log:

- Erros de compilação C#: linhas com `error CS####`, formato `Assets/Scripts/Arquivo.cs(linha,coluna): error CS0103: ...`.
- `Scripts have compiler errors` ou `executeMethod class 'BuildScript' could not be found` = o projeto não compilou (veja os `error CS` acima no log).
- Marcadores do BuildScript: `[BuildScript] COMPILE_OK`, `COMPILE_FAILED`, `BUILD_OK`, `BUILD_FAILED`.
- Build do Android: procure `Build Finished, Result:` e erros de Gradle (`FAILURE: Build failed`, `What went wrong:`).
- Warnings (`warning CS`) não fazem falhar.

```powershell
Select-String -Path Logs\build-check.log -Pattern 'error CS\d+'
```

## Estrutura

- `Assets/Scripts/` – código do app.
- `Assets/Editor/` – builders de cenas/prefabs (`*SceneBuilder.cs`, `*PrefabBuilder.cs`) e `BuildScript.cs`.
- `Assets/Scenes/` – cenas; as que entram no APK vêm de File > Build Settings (`ProjectSettings/EditorBuildSettings.asset`).

## Regras

- Não faça commit/push sem a Giovanna pedir.
- Não descarte nem reverta alterações locais dela.
