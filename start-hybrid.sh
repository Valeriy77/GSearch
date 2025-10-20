#!/bin/bash

echo "=========================================="
echo "  GSearch - Hybrid Deployment"
echo "  APIs: Local (.NET SDK)"
echo "  Monitoring: Docker"
echo "=========================================="
echo ""

# Check if .NET is installed
if ! command -v dotnet &> /dev/null; then
    echo "❌ Error: .NET SDK is not installed"
    exit 1
fi

echo "✅ .NET SDK found: $(dotnet --version)"
echo ""

# Check if Docker is running
if ! docker info > /dev/null 2>&1; then
    echo "❌ Error: Docker is not running"
    exit 1
fi

echo "✅ Docker is running"
echo ""

# Build the .NET projects
echo "🔨 Building .NET projects..."
dotnet build GSearch.sln --nologo

if [ $? -ne 0 ]; then
    echo "❌ Error: Failed to build .NET projects"
    exit 1
fi

echo "✅ .NET projects built successfully"
echo ""

# Start Prometheus and Grafana in Docker
echo "🚀 Starting Prometheus and Grafana..."
docker-compose up -d prometheus grafana

if [ $? -ne 0 ]; then
    echo "❌ Error: Failed to start monitoring services"
    exit 1
fi

echo "✅ Monitoring services started"
echo ""

# Create a script to run both APIs
cat > /tmp/run-apis.sh << 'EOF'
#!/bin/bash

# Function to cleanup on exit
cleanup() {
    echo ""
    echo "🛑 Stopping APIs..."
    kill $SEARCH_PID $CRAWLER_PID 2>/dev/null
    wait
    echo "✅ APIs stopped"
    exit 0
}

trap cleanup SIGINT SIGTERM

cd /home/val/dev/projects/gsearch

echo "Starting Search API..."
dotnet run --project src/GSearch.SearchApi/GSearch.SearchApi.csproj --urls=http://localhost:5000 > /tmp/search-api.log 2>&1 &
SEARCH_PID=$!

echo "Starting Crawler API..."
dotnet run --project src/GSearch.Crawler/GSearch.Crawler.csproj --urls=http://localhost:5142 > /tmp/crawler-api.log 2>&1 &
CRAWLER_PID=$!

echo ""
echo "=========================================="
echo "  All Services Running"
echo "=========================================="
echo "Search API:      http://localhost:5000"
echo "Crawler API:     http://localhost:5142"
echo "Prometheus:      http://localhost:9090"
echo "Grafana:         http://localhost:3000 (admin/admin)"
echo "=========================================="
echo ""
echo "📋 Logs:"
echo "  Search API:  tail -f /tmp/search-api.log"
echo "  Crawler API: tail -f /tmp/crawler-api.log"
echo ""
echo "Press Ctrl+C to stop all services..."
echo ""

# Wait for processes
wait $SEARCH_PID $CRAWLER_PID
EOF

chmod +x /tmp/run-apis.sh

echo "=========================================="
echo "  Starting APIs locally..."
echo "=========================================="
echo ""
echo "💡 Tip: Open another terminal to interact with the services"
echo "💡 Logs will be written to /tmp/search-api.log and /tmp/crawler-api.log"
echo ""
echo "⏳ Starting APIs (this may take a moment)..."
echo ""

sleep 2

# Execute the API runner script
/tmp/run-apis.sh
