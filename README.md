> **現在作成中です。**

# Apple Keyboard Remapper for Windows

Apple製US配列Bluetoothキーボード向けのキー変換アプリです。Windows 11の日本語IMEを使う環境で、左右のCommandキーから日本語入力の有効化／英数への切り替えができます。

## Windowsのキーボード配列

Windowsのハードウェアキーボードレイアウトは「日本語キーボード (106/109 キー)」のままで利用できます。日本語の表示言語や日本語IMEの設定を変更する必要はありません。日本語IMEでローマ字入力や変換を利用できます。

アプリはApple US配列の物理キー位置とShift状態から刻印上の文字を判定し、現在のWindowsキーボードレイアウトでその文字を入力するキーとShift状態に変換します。数字や記号のShift組み合わせも対象です。Windowsのキーボードレイアウト設定自体は変更しません。

## 既定のキー設定

| キーボードのキー | Windowsに送るキー |
| --- | --- |
| 左Command（左Windowsキー） | IME ON（日本語入力） |
| 右Command（右Windowsキー） | IME OFF（英数） |
| 左Option（左Altキー） | 左Windowsキー |
| 右Option | Altキー（既定の動作） |

変換先はWindowsの日本語IMEが認識する仮想キーです。かな／英数の動作は、Windowsに日本語IMEがインストールされ有効になっている必要があります。

日本語入力への切り替えにはIME ONを使い、ローマ字入力モードを設定します。かな入力モードへの切り替えは行いません。

## 使い方

1. `AppleKeyboardRemapper-Setup.exe` を実行してインストールします。
2. スタートメニューから **Apple Keyboard Remapper** を起動します。
3. 一覧の入力キーと変換後のキーを選び、**保存して適用**を押します。
4. 必要ならインストーラーの「Windowsへのサインイン時に自動起動する」を有効にします。

US配置の文字キーはスキャンコードから刻印どおりの文字を判定し、現在の配列に合う仮想キーイベントとしてWindowsの日本語IMEに渡します。日本語入力へ切り替える際はIMEをローマ字入力に設定します。キー候補には英数字、記号、ファンクションキー、修飾キーなどが含まれます。入力キーの重複は保存時に通知されます。設定は `%APPDATA%\AppleKeyboardRemapper\settings.json` に保存されます。

## ビルドとテスト

Windows 11と.NET 10 SDKが必要です。

```powershell
dotnet restore AppleKeyboardRemapper.sln
dotnet test AppleKeyboardRemapper.sln --configuration Release
```

GitHub ActionsはPull Requestでビルドと単体テストを実行します。`main`へのマージ後（`main`へのpush時）は自己完結型アプリをInno Setupでインストーラー化し、Actionsの **Artifacts** に90日間アップロードするとともに、`build-<commit SHA>` のGitHub Releaseへインストーラーを添付します。生成物はCI実行中に`release`フォルダーへ出力されます。

## 動作方式と注意点

これはBluetooth HIDドライバーやカーネルドライバーではなく、Windowsの低レベルキーボードフックを使うユーザーモードアプリです。Bluetoothを含むWindows上のキーボード入力を変換するため、専用ドライバーの署名や再起動は不要ですが、変換中はアプリを起動しておく必要があります。UACのセキュアデスクトップなど、通常のアプリが入力できない画面では動作しません。
