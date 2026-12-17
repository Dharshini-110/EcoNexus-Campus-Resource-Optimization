# EcoNexus – Campus Resource Utilization and Energy Optimization System

## Project Overview

EcoNexus is a web-based campus resource management and energy optimization system designed to improve the utilization of institutional spaces, monitor equipment, manage maintenance activities, and support energy-saving decisions.

The system provides separate access for Administrators and Facility Managers, helping institutions manage campus resources efficiently through a centralized platform.

## Technologies Used

### Frontend
- Angular
- TypeScript
- HTML5
- CSS3

### Backend
- C#
- ASP.NET Core Web API
- Entity Framework Core

### Database
- MySQL Server 8.0
- MySQL Workbench

## Key Features

- **User Management:** Separate Administrator and Facility Manager registration, login, and approval.
- **Dashboard:** Role-based dashboards for monitoring campus activities.
- **Space Management:** Manage classrooms, laboratories, seminar halls, occupied spaces, and available spaces.
- **Room Reallocation:** Suggest suitable alternative rooms within the same department, subject to Administrator approval.
- **Equipment Management:** Maintain campus equipment records and categories.
- **Energy Optimization:** Record energy consumption and calculate estimated energy and cost savings.
- **Maintenance Management:** Report damaged equipment, approve repairs, and track maintenance status.
- **Alerts and Notifications:** Display important campus updates and system alerts.
- **Reports and Insights:** Support resource monitoring and management decisions.

## Project Structure

```text
EcoNexus/
│
├── src/
│   └── app/
│       ├── services/
│       └── application files
│
├── CampusResource.API/
│   ├── Controllers/
│   ├── Models/
│   ├── Services/
│   ├── Migrations/
│   └── Program.cs
│
├── angular.json
├── package.json
├── package-lock.json
└── README.md
```

## Prerequisites

Install the following software before running the project:

- Node.js and npm
- Angular CLI
- .NET SDK
- MySQL Server 8.0
- MySQL Workbench
- Visual Studio Code or Visual Studio

## Installation and Execution

### 1. Clone the Repository

```bash
git clone https://github.com/Dharshini-110/EcoNexus-Campus-Resource-Optimization.git
```

### 2. Run the Angular Frontend

Open the project folder in the terminal:

```bash
npm install
```

Start the Angular development server:

```bash
ng serve
```

Open your browser:

```text
http://localhost:4200/
```

### 3. Configure and Run the Backend

Open another terminal:

```bash
cd CampusResource.API
```

Configure the MySQL connection string and required application secrets securely.

Apply database migrations if required:

```bash
dotnet ef database update
```

Start the backend:

```bash
dotnet run --urls http://localhost:5203
```

## Energy Savings Calculation

EcoNexus uses the following formulas to estimate energy and cost savings:

**Energy Saved (kWh)**

Power Consumption (kW) × Time Saved (Hours)

**Cost Saved (₹)**

Energy Saved (kWh) × Electricity Tariff (₹/kWh)

## Future Enhancements

- Integration with IoT-based smart energy meters.
- Real-time energy consumption monitoring.
- Advanced analytics and predictive energy optimization.
- Automated notification and reporting enhancements.

## Author

**Dharshini-110**

## License

This project is developed for academic purposes.
