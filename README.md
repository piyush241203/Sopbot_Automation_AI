# <p align="center">🛍️ ShopBot — AI Shopping Assistant</p>

<!-- <p align="center">
  <img src="shopbot_banner_1777817378525.png" alt="ShopBot Banner" width="800">
</p> -->

<p align="center">
  <b>Automated shopping assistant</b> — buy products on Amazon and Flipkart using plain English commands.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-8.0-blue?style=for-the-badge&logo=dotnet" alt=".NET 8">
  <img src="https://img.shields.io/badge/Selenium-WebDriver-green?style=for-the-badge&logo=selenium" alt="Selenium">
  <img src="https://img.shields.io/badge/AI-Groq--LLaMA3-purple?style=for-the-badge" alt="Groq AI">
  <!-- <img src="https://img.shields.io/badge/License-MIT-yellow?style=for-the-badge" alt="License"> -->
</p>

---

## 🌟 Overview

**ShopBot** is a high-performance, AI-powered automation tool designed to streamline your online shopping experience. By leveraging **Selenium WebDriver** and **Natural Language Processing (NLP)** via the Groq API, ShopBot understands your shopping intent and executes the entire purchase flow—from searching to checking out—with human-like behavior to bypass bot detection.

### ✨ Key Features
- 🧠 **Natural Language Processing**: Parses commands like *"buy a red t-shirt on Amazon"* using Groq/LLaMA-3.
- 🤖 **Human-Like Automation**: Simulates realistic typing, mouse movements, and scrolling to avoid anti-bot triggers.
- 🔐 **Secure Credential Management**: Encrypted storage for platform credentials, prompting only once.
- 🍪 **Smart Session Handling**: Caches session cookies to keep you logged in for up to 12 hours.
- 🔄 **Multi-Platform Routing**: Automatically picks the best platform if one isn't specified.
- 📱 **Mobile & Desktop Support**: Specialized handlers for OTP-based logins (Blinkit, Meesho).

---

## 🏗️ Architecture & Folder Structure

ShopBot is built with a modular, extensible architecture following SOLID principles.

```mermaid
graph TD
    A[User Input] --> B[Program.cs REPL]
    B --> C[CommandParser]
    C --> D{Intent Parsed?}
    D -- Yes --> E[TaskExecutor]
    D -- No --> B
    E --> F[PlatformRouter]
    F --> G[Platform Implementation]
    G --> H[BrowserManager]
    H --> I[HumanBehavior]
    I --> J[Target Site]
```

### 📁 Directory Layout

| Folder | Description |
| :--- | :--- |
| **`Automation/`** | Contains the core `PlatformBase` class defining the shopping lifecycle. |
| **`Config/`** | Global settings, timeouts, and configuration management (`AppConfig.cs`). |
| **`Core/`** | The heart of the bot: `BrowserManager` (Selenium), `CredentialManager`, and `HumanBehavior`. |
| **`Models/`** | Data structures for `UserCredentials`, `ParsedCommands`, and task results. |
| **`Platforms/`** | Platform-specific logic for Amazon, Flipkart, Blinkit, and Meesho. |
| **`Services/`** | Higher-level services like `AIService`, `CommandParser`, and `TaskExecutor`. |
| **`data/`** | Local storage for credentials and session cookies (excluded from Git). |

---

## 🚀 Getting Started

### 📋 Prerequisites
- **.NET 8 SDK**: [Download here](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Google Chrome**: Ensure you have the latest version installed.
- **Groq API Key** (Optional but Recommended): [Get it here](https://console.groq.com/keys)

### 📥 Installation & Run

1. **Clone the repository**:
   ```bash
   git clone https://github.com/piyush241203/Sopbot_Automation_AI.git
   cd ShopBot
   ```

2. **Quick Start (Windows)**:
   Double-click `run.bat` or run:
   ```cmd
   run.bat
   ```

3. **Quick Start (Linux/macOS)**:
   ```bash
   chmod +x run.sh
   ./run.sh
   ```

4. **Manual Build**:
   ```bash
   dotnet restore
   dotnet run -c Release
   ```

---

## 💡 Usage Examples

Once the ShopBot terminal opens, you can interact with it using natural language:

- **Direct Purchase**: `buy iphone 15 pro max`
- **Platform Specific**: `buy whey protein on flipkart`
- **Grocery Shopping**: `buy 1kg sugar on blinkit`
- **Exploration**: `search gaming laptops on amazon`
- **Direct Navigation**: `open https://www.amazon.com`

### ⚙️ Configuration
You can fine-tune the bot's behavior in `Config/AppConfig.cs`:
- `MinTypingDelay`: Milliseconds between keystrokes.
- `Headless`: Set to `true` to run Chrome in the background.
- `CookieMaxAgeHours`: How long to keep sessions alive.

---

## 🛡️ Security & Privacy
- **Local Storage**: All credentials and session cookies are stored locally in the `data/` folder.
- **Git Ignore**: The `.gitignore` file is pre-configured to ensure your sensitive `data/` folder is never pushed to a public repository.
- **Human Verification**: For OTP-based platforms, ShopBot pauses and allows you to enter the code manually in the browser.

---

## 🤝 Contributing
Contributions are welcome! To add a new platform:
1. Inherit from `PlatformBase.cs`.
2. Implement the required selectors and logic.
3. Register the platform in `PlatformRouter.cs`.

---

<p align="center">
  Made with ❤️ by the Piyush Ninawe
</p>