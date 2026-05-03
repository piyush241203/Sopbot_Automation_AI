// run.sh placeholder
#!/usr/bin/env bash
set -e

echo "============================================================"
echo " ShopBot - Setup and Run"
echo "============================================================"
echo

# Check .NET
if ! command -v dotnet &>/dev/null; then
    echo "[ERROR] .NET SDK not found!"
    echo "Install it from: https://dotnet.microsoft.com/download/dotnet/8.0"
    exit 1
fi

echo "[OK] .NET SDK: $(dotnet --version)"

# Restore
echo
echo "[Step 1/3] Restoring packages..."
dotnet restore ShopBot.csproj

# Build
echo
echo "[Step 2/3] Building..."
dotnet build ShopBot.csproj -c Release --no-restore

# Optional: export your Groq key for smarter command parsing
# export GROQ_API_KEY="gsk_your_key_here"

# Run
echo
echo "[Step 3/3] Starting ShopBot..."
echo
dotnet run --project ShopBot.csproj -c Release