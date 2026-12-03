# 把 TinyClicker 上传到 GitHub 私人仓库

这份教程假设你已经在 Windows 上准备好项目文件夹。仓库建议命名为 `tiny-clicker`，并选择 **Private（私有）**。

先选一种方式：

| 方式 | 需要安装 Git | 适合谁 |
| --- | --- | --- |
| A. 网页上传 | 不需要 | 第一次用 GitHub，只想先把代码存起来 |
| B. Git 命令行 | 需要 | 以后会持续修改、经常提交 |
| C. GitHub Desktop | 自带 Git | 喜欢图形界面、不想记命令 |

如果运行 `git --version` 提示“不是内部或外部命令”，说明这台电脑还没有安装 Git。可以直接用方式 A。

---

## 上传前先检查

需要上传的内容是项目根目录里的源码和文档，**不要**上传这些内容：

- `dist\`：本机编译出来的 exe 和测试程序。它已经写进 `.gitignore`，用 Git 提交时会自动忽略。
- 任何 `settings.ini`、日志、临时截图。
- 含有密码、Token、邮箱验证码的文件。

私有仓库也不等于保险箱，不要提交密码或访问令牌。

项目的 `.gitignore` 已经包含：

```gitignore
/dist/
/bin/
/obj/
.vs/
*.user
settings.ini
*.log
```

---

## 方式 A：网页上传（推荐，不用装 Git）

### 1. 创建私有空仓库

1. 登录 [GitHub](https://github.com/)。
2. 右上角 `+` → **New repository**。
3. 填写：
   - **Repository name**：`tiny-clicker`
   - **Description**：可填 `A tiny Windows auto clicker`
   - **Visibility**：选择 **Private**
4. 下方的 **Add a README file**、**Add .gitignore**、**Choose a license** 全部不要勾选。
   - 项目里已经有 README 和 .gitignore，远程再初始化会造成第一次上传冲突。
5. 点击 **Create repository**。

创建后会看到一个空仓库页面。

### 2. 上传项目

1. 在空仓库页面点击 **uploading an existing file**，或点击 **Add file** → **Upload files**。
2. 在 Windows 资源管理器中打开项目文件夹（也就是包含 `README.md` 的那个 `tiny-clicker` 文件夹）。
3. 选中以下内容，一起拖到浏览器上传区域：

```text
assets\
docs\
scripts\
src\
tests\
.gitattributes
.gitignore
build.bat
GITHUB_PRIVATE_REPO.md
README.md
```

**不要**选中：

```text
dist\
scratch\
```

注意：

- 要拖“项目文件夹里面的内容”，不要拖整个 `tiny-clicker` 文件夹。否则仓库里会多一层 `tiny-clicker\`，看起来像 `tiny-clicker/tiny-clicker/src/...`。
- 如果上传页面显示的是一个文件夹，点进去确认能看到 `src/Program.cs`、`README.md`、`build.bat`。
- 浏览器一次传不完可以分两批，但要保证目录结构不变。
- 不要上传 `.exe`。源码可以随时用 `build.bat` 重建；如果确实需要发布二进制，见文末「可选：发布 exe」。

### 3. 提交

1. 在页面底部的 **Commit changes** 区域填写：

```text
chore: initial TinyClicker v1.2.1
```

2. 点击 **Commit changes**。
3. 回到仓库首页，确认：
   - 仓库名称旁边有 **Private** 标记；
   - 文件列表里有 `src`、`docs`、`README.md`、`build.bat`；
   - README 里的界面截图能正常显示。

上传完成。

---

## 方式 B：Git 命令行

适合准备长期维护这个项目的人。以下命令在 Windows 的 PowerShell 或 CMD 中执行。

### 1. 安装 Git

下载并安装 [Git for Windows](https://git-scm.com/download/win)，安装时保持默认选项即可。安装完成后重新打开终端：

```bat
git --version
```

能输出版本号就表示安装成功。

### 2. 配置提交身份

```bat
git config --global user.name "你的名字"
git config --global user.email "你的GitHub邮箱"
```

只想公开提交但不想暴露真实邮箱时，可以到 GitHub 的 **Settings → Emails** 开启 **Keep my email addresses private**，使用页面提供的 `xxxxx+用户名@users.noreply.github.com` 作为邮箱。

可选：让中文文件名正常显示：

```bat
git config --global core.quotepath false
```

### 3. 在 GitHub 创建空私库

按方式 A 的第 1 步创建 `tiny-clicker`，同样选择 **Private**，不要勾选 README / .gitignore / license。

复制仓库页面给出的 HTTPS 地址，形如：

```text
https://github.com/你的用户名/tiny-clicker.git
```

### 4. 初始化本地仓库并推送

在项目根目录执行：

```bat
cd /d "你的项目路径\tiny-clicker"

git init
git add .
git status
```

先看 `git status` 的输出：

- 应该能看到 `src/`、`assets/`、`README.md`、`build.bat` 等；
- **不应该**看到 `dist/`；
- 如果看到了 `dist/`，先确认 `.gitignore` 存在且内容正确，再执行 `git rm -r --cached dist`（只在需要时）。

确认无误后：

```bat
git commit -m "feat: TinyClicker v1.2.1"
git branch -M main
git remote add origin https://github.com/你的用户名/tiny-clicker.git
git push -u origin main
```

### 5. 第一次 push 的登录

Git for Windows 通常自带 Git Credential Manager。执行 `git push` 时：

1. 弹出浏览器登录 GitHub；
2. 授权 Git Credential Manager；
3. 回到终端，看到 `main -> main` 即成功。

如果无法使用浏览器登录，可以使用 Personal Access Token（PAT）：

1. GitHub → **Settings** → **Developer settings** → **Personal access tokens**。
2. 推荐 **Fine-grained tokens** → **Generate new token**。
3. **Repository access** 选择 **Only select repositories**，只勾选 `tiny-clicker`。
4. **Repository permissions**：
   - **Contents**：Read and write
   - **Metadata**：Read-only（通常会默认选中）
5. 生成后复制 Token，在 Git 要求输入密码时粘贴 Token。

注意：

- Token 只显示一次；
- 不要把 Token 写进 README、代码、远程 URL 或截图；
- 更不要把 Token 提交到仓库。

### 6. 验证

打开：

```text
https://github.com/你的用户名/tiny-clicker
```

确认页面有 **Private** 标记，文件结构与本地一致。

---

## 方式 C：GitHub Desktop（图形界面）

1. 下载并安装 [GitHub Desktop](https://desktop.github.com/)，登录 GitHub。
2. 点击 **File → Add local repository**，选择本地的 `tiny-clicker` 文件夹。
3. 如果提示该文件夹还不是 Git 仓库，点击 **create a repository**，按提示在这个文件夹初始化。
4. 在左下角填写提交说明，例如 `feat: TinyClicker v1.2.1`，点击 **Commit to main**。
5. 点击顶部的 **Publish repository**。
6. 在发布窗口中：
   - **Name**：`tiny-clicker`
   - **Keep this code private**：**必须勾选**
   - 选择你的 GitHub 账号
7. 点击 **Publish repository**，完成。

发布后到 GitHub 网页确认仓库有 **Private** 标记。

---

## 确认仓库确实是私有的

打开仓库首页，在仓库名旁边应该能看到：

```text
Private
```

也可以进入 **Settings → General**，页面底部会显示当前可见性。

如果误建成了公开仓库：

1. 进入仓库 **Settings → General**；
2. 拉到最下面的 **Danger Zone**；
3. 点击 **Change repository visibility**；
4. 选择 **Make private**，按提示输入仓库名确认。

已经被公开索引、缓存或 fork 的内容不保证能完全收回，所以最好一开始就选 Private。

---

## 以后怎么更新代码

### 网页方式

- 修改单个文件：打开文件 → 铅笔图标 → 编辑 → **Commit changes**。
- 新增文件：**Add file** → **Upload files** → 提交。

### Git 命令行方式

```bat
cd /d "你的项目路径\tiny-clicker"
git status
git add -A
git commit -m "描述这次改了什么"
git push
```

### GitHub Desktop 方式

修改文件后，左侧会显示变更；填写提交说明 → **Commit to main** → **Push origin**。

---

## 常见报错

| 报错 | 原因与处理 |
| --- | --- |
| `fatal: not a git repository` | 当前目录不对。先 `cd /d` 到包含 `README.md` 和 `src` 的 `tiny-clicker` 文件夹。 |
| `remote: Repository not found` | 仓库地址写错，或私有仓库没有登录权限，或登录的不是仓库所属账号。检查 `git remote -v`。 |
| `Authentication failed` | Token 无效/过期，或 Git Credential Manager 未登录。重新登录或重新生成 Token。 |
| `src refspec main does not match any` | 还没有 `main` 分支。先执行 `git add .` 和 `git commit`，再 `git branch -M main`。 |
| `failed to push some refs` / `fetch first` | 远程仓库已有 README 等提交。最简单的做法是删掉远程空仓库后重建（不勾选 README），再重新 push；也可以执行 `git pull origin main --allow-unrelated-histories`，解决冲突后提交并 push。 |
| `Support for password authentication was removed` | GitHub 不接受账号密码，改用浏览器登录或 PAT。 |
| 中文文件名显示成 `\346\226\207...` | 执行 `git config --global core.quotepath false`，只影响显示，不影响文件内容。 |
| `dist/` 出现在待提交列表 | `.gitignore` 没生效或已被旧提交跟踪。检查文件内容；必要时 `git rm -r --cached dist` 后再提交。 |

---

## 安全检查清单

- [ ] 仓库是 Private。
- [ ] `.gitignore` 已上传，`dist/` 没有被提交。
- [ ] 没有提交 Token、密码、私钥、个人配置。
- [ ] 提交前执行过 `git status`，确认文件列表符合预期。
- [ ] GitHub 账号开启了双重验证（2FA）。
- [ ] 只把自己信任的人加为 Collaborator。

邀请协作者：仓库 **Settings → Collaborators and teams → Add people**。

---

## 可选：发布 exe

如果希望别人（或自己在另一台电脑上）直接从仓库下载现成的 exe：

1. 先按上面的步骤上传源码；
2. 打开仓库的 **Releases** → **Draft a new release**；
3. **Choose a tag** 填 `v1.2.1`；
4. 标题填 `TinyClicker v1.2.1`；
5. 把本机的 `dist\TinyClicker.exe` 拖到附件区域；
6. 点击 **Publish release**。

私有仓库的 Release 同样只对有权访问该仓库的人可见。源码仓库本身仍然建议不提交 `dist\`。

---

## 一句话流程

```text
创建 Private 空仓库
→ 上传源码（不要 dist）
→ Commit
→ 确认 Private
→ 以后按需 push 更新
```
