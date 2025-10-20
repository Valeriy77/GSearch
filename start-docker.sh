#!/bin/bash

echo "=========================================="
echo "  GSearch - Docker Deployment Script"
echo "=========================================="
echo ""

# Check if Docker is running
if ! docker info > /dev/null 2>&1; then
    echo "❌ Error: Docker is not running. Please start Docker first."
    exit 1
fi

echo "✅ Docker is running"
echo ""

# Check if docker-compose is available
if ! command -v docker-compose &> /dev/null; then
    echo "❌ Error: docker-compose is not installed"
    exit 1
fi

echo "✅ docker-compose is available"
echo ""

echo "🔨 Building Docker images..."
docker-compose build

if [ $? -ne 0 ]; then
    echo "❌ Error: Failed to build Docker images"
    exit 1
fi

echo ""
echo "✅ Docker images built successfully"
echo ""

echo "🚀 Starting all services..."
docker-compose up -d

if [ $? -ne 0 ]; then
    echo "❌ Error: Failed to start services"
    exit 1
fi

echo ""
echo "✅ All services started successfully!"
echo ""

echo "=========================================="
echo "  Services Status"
echo "=========================================="
docker-compose ps
echo ""

echo "=========================================="
echo "  Access URLs"
echo "=========================================="
echo "Search API:      http://localhost:5000"
echo "  - Health:      http://localhost:5000/api/health"
echo "  - Metrics:     http://localhost:5000/metrics"
echo ""
echo "Crawler API:     http://localhost:5142"
echo "  - Health:      http://localhost:5142/api/crawler/health"
echo "  - Metrics:     http://localhost:5142/metrics"
echo ""
echo "Prometheus:      http://localhost:9090"
echo "  - Targets:     http://localhost:9090/targets"
echo ""
echo "Grafana:         http://localhost:3000"
echo "  - Username:    admin"
echo "  - Password:    admin"
echo "=========================================="
echo ""

echo "📊 Waiting for services to be healthy..."
sleep 10

echo ""
echo "🔍 Testing services..."

# Test Search API
if curl -s http://localhost:5000/api/health > /dev/null; then
    echo "✅ Search API is healthy"
else
    echo "⚠️  Search API might still be starting..."
fi

# Test Crawler API
if curl -s http://localhost:5142/api/crawler/health > /dev/null; then
    echo "✅ Crawler API is healthy"
else
    echo "⚠️  Crawler API might still be starting..."
fi

# Test Prometheus
if curl -s http://localhost:9090/-/healthy > /dev/null; then
    echo "✅ Prometheus is healthy"
else
    echo "⚠️  Prometheus might still be starting..."
fi

# Test Grafana
if curl -s http://localhost:3000/api/health > /dev/null; then
    echo "✅ Grafana is healthy"
else
    echo "⚠️  Grafana might still be starting..."
fi

echo ""
echo "=========================================="
echo "  Quick Commands"
echo "=========================================="
echo "View logs:           docker-compose logs -f"
echo "Stop services:       docker-compose down"
echo "Restart services:    docker-compose restart"
echo "View status:         docker-compose ps"
echo "=========================================="
echo ""
echo "🎉 Deployment complete! Visit the URLs above to access the services."
echo ""
