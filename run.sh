#!/usr/bin/env bash
set -e

# ShopBot - Premium Run Script (Bash)
# ============================================================

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
MAGENTA='\033[0;35m'
CYAN='\033[0;36m'
NC='\033[0m' # No Color

clear
echo -e "${MAGENTA}"
echo "  ____  _                 ____        _   "
echo " / ___|| |__   ___  _ __ | __ )  ___ | |_ "
echo " \___ \| '_ \ / _ \| '_ \|  _ \ / _ \| __|"
echo "  ___) | | | | (_) | |_) | |_) | (_) | |_ "
echo " |____/|_| |_|\___/| .__/|____/ \___/ \__|"
echo "                   |_|  v1.0  by ShopBot   "
echo -e "${NC}"
echo -e "${BLUE}============================================================${NC}"
echo -e "${CYAN}  Checking Environment and Launching ShopBot...${NC}"
echo -e "${BLUE}============================================================${NC}"
echo

# 1. Check .NET SDK
echo -e "[${YELLOW}Step 1/4${NC}] Verifying .NET 8 SDK..."
if ! command -v dotnet &>/dev/null; then
    echo -e "${RED}[ERROR] .NET SDK not found!${NC}"
    echo "Please download and install .NET 8 SDK from:"
    echo "  https://dotnet.microsoft.com/download/dotnet/8.0"
    exit 1
fi

DOTNET_VER=$(dotnet --version)
DOTNET_MAJOR=$(echo $DOTNET_VER | cut -d. -f1)

if [ "$DOTNET_MAJOR" -lt 8 ]; then
    echo -e "${RED}[ERROR] .NET 8 or higher is required. Found version: $DOTNET_VER${NC}"
    exit 1
fi
echo -e "${GREEN}[OK] .NET SDK${NC} (version $DOTNET_VER)"

# 2. Check Google Chrome
echo -e "[${YELLOW}Step 2/4${NC}] Verifying Google Chrome..."
if ! command -v google-chrome &>/dev/null && ! command -v google-chrome-stable &>/dev/null && ! command -v chromium &>/dev/null; then
    echo -e "${YELLOW}[Warning] Google Chrome not found in PATH.${NC}"
    echo "The bot might fail if Chrome is not installed."
else
    echo -e "${GREEN}[OK] Browser found.${NC}"
fi

# 3. Setup Directories and Config
echo -e "[${YELLOW}Step 3/4${NC}] Initializing workspace..."
mkdir -p data/cookies

# Check for Groq API Key
if [ -z "$GROQ_API_KEY" ]; then
    echo
    echo -e "${CYAN}[Info] GROQ_API_KEY is not set in environment.${NC}"
    echo "Smarter parsing is disabled. Would you like to set it for this session?"
    read -p "[y/n] or Press Enter to skip: " SET_KEY
    if [[ "$SET_KEY" =~ ^[Yy]$ ]]; then
        read -sp "Enter your Groq API Key: " GROQ_API_KEY
        echo
        export GROQ_API_KEY
        echo -e "${GREEN}[OK] Key set for this session.${NC}"
    else
        echo -e "${YELLOW}[Info] Skipping AI parsing. Using built-in heuristics.${NC}"
    fi
fi

# 4. Build and Run
echo
echo -e "[${YELLOW}Step 4/4${NC}] Building and Starting..."
echo

# Build
echo -e "${BLUE}--- Restoring and Building ---${NC}"
dotnet build ShopBot.csproj -c Release
if [ $? -ne 0 ]; then
    echo -e "${RED}[ERROR] Build failed.${NC}"
    exit 1
fi

# Run
echo
echo -e "${GREEN}[SUCCESS] Launching ShopBot...${NC}"
echo
dotnet run --project ShopBot.csproj -c Release --no-build

if [ $? -ne 0 ]; then
    echo
    echo -e "${RED}[ERROR] ShopBot exited with an error.${NC}"
fi

echo
echo -e "${BLUE}============================================================${NC}"
echo " Done."