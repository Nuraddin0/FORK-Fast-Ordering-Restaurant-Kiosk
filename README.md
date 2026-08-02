# FORK (Fast Ordering Restaurant Kiosk)

FORK is a fast, responsive, and modern self-service restaurant kiosk application built with ASP.NET Core Razor Pages (.NET 10). It features a customer-facing ordering interface, a Kitchen Display System (KDS), a Manager administration panel, and machine learning-powered product recommendations.

## Features

- **Customer Kiosk**: Browse the menu, customize items, and place orders through an intuitive cart system.
- **Smart Recommendations**: Integrates with a Python FastAPI Machine Learning service to suggest items based on the user's cart contents.
- **Kitchen Display System (KDS)**: Real-time order synchronization using **SignalR** to alert the kitchen of new orders immediately.
- **Manager Dashboard**: Secure, role-based administration area to manage menu items, track active orders, and view sales statistics.
- **Robust Architecture**: Built using SOLID principles, utilizing the Repository Pattern and Interface-based Dependency Injection.
- **High Performance**: Uses raw ADO.NET for lightning-fast database interactions.
- **Automated Testing**: Comprehensive unit and integration test coverage using xUnit, Moq, and `WebApplicationFactory`.

## Technology Stack

- **Framework**: .NET 10 / ASP.NET Core Razor Pages
- **Real-time**: SignalR
- **Data Access**: ADO.NET (SQL Server)
- **Logging**: Serilog
- **Frontend**: Bootstrap 5, Vanilla JavaScript, HTML5/CSS3
- **Testing**: xUnit, Moq, WebApplicationFactory (`Microsoft.AspNetCore.Mvc.Testing`)

## Getting Started

### Prerequisites
- .NET 10 SDK
- SQL Server (LocalDB or standard instance)
- Python (for the ML Recommendation Microservice)

### Setup & Run

1. **Clone the repository:**
   ```bash
   git clone https://github.com/Nuraddin0/FORK-Fast-Ordering-Restaurant-Kiosk.git
   cd FORK-Fast-Ordering-Restaurant-Kiosk
   ```

2. **Configure the Database:**
   Update the `DefaultConnection` string in `appsettings.json` to point to your local SQL Server instance. Ensure your database schema is properly established.

3. **Run the Application:**
   ```bash
   dotnet run --project FORK/FORK.csproj
   ```

4. **Run the Tests:**
   The solution includes a robust standalone testing project.
   ```bash
   dotnet test FORK.Tests/FORK.Tests.csproj
   ```

## Project Structure

- `Pages/`: Razor pages and ViewModels for the Kiosk, KDS, and Manager portals.
- `Repositories/`: ADO.NET data access logic implementation and abstract interfaces (`IMenuItemRepository`, `IOrderRepository`).
- `Services/`: External service integrations (e.g., IMLRecommendationService).
- `Hubs/`: SignalR hubs for real-time WebSocket communication.
- `FORK.Tests/`: Dedicated test suite containing unit tests and integration tests spanning the application pipeline.

## License
MIT License