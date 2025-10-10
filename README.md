# Doctor-Patient System Backend

## Overview
A comprehensive ASP.NET Core Web API system that allows patients to register, book appointments with doctors, and enables doctors to manage their patients and appointments.

## Features Implemented

### 🔐 Authentication & Authorization
- **ASP.NET Identity** with JWT token authentication
- **Role-based authorization** (Doctor, Patient)
- **Default doctor account**: `doctor@demo.com` / `123456`
- **Login by email or phone number**
- **Blocked patients cannot login**

### 👥 Patient Management
- **Patient registration** with comprehensive validation
- **Profile management** (update personal details, photo)
- **Remote validation** for email/phone uniqueness
- **Patient blocking/unblocking** by doctors
- **Illness history tracking**

### 📅 Appointment Booking System
- **1-hour slot booking** system
- **Slot availability checking** (no conflicts)
- **Advance booking limit** (2 months max)
- **Booking status management** (Pending, Confirmed, Rejected, Cancelled, Completed)
- **Calendar view** with color-coded bookings
- **Revisit booking** by doctors

### 💳 Payment Integration
- **Stripe payment processing** (₹500 per booking)
- **Payment confirmation** required for booking
- **Automatic refunds** on cancellation
- **Credit card only** payments

### 📧 Email Notifications
- **Booking confirmation** emails
- **Status change** notifications
- **Payment confirmation** emails
- **Refund notifications**

### 🏥 Doctor Features
- **Patient list management**
- **Booking approval/rejection**
- **Calendar view** with filters
- **Clinic hours configuration**
- **Vacation management**
- **Patient blocking/unblocking**

## Technology Stack

- **.NET 9.0** with ASP.NET Core Web API
- **Entity Framework Core** (Code First)
- **SQL Server** database
- **JWT Authentication**
- **Stripe.net** for payments
- **SMTP** for email notifications
- **Swagger/OpenAPI** documentation

## API Endpoints

### Authentication
- `POST /api/auth/register` - Patient registration
- `POST /api/auth/login` - User login
- `GET /api/auth/check-email` - Email uniqueness check
- `GET /api/auth/check-phone` - Phone uniqueness check
- `GET /api/auth/profile` - Get user profile
- `PUT /api/auth/profile` - Update user profile

### Patient Management
- `GET /api/patient` - Get all patients (Doctor only)
- `GET /api/patient/{id}` - Get patient details
- `PUT /api/patient/{id}/block` - Block/unblock patient

### Booking Management
- `POST /api/booking` - Create booking (Patient)
- `GET /api/booking/patient` - Get patient bookings
- `GET /api/booking/doctor` - Get doctor bookings
- `GET /api/booking/calendar` - Get calendar view
- `PUT /api/booking/{id}` - Update booking
- `DELETE /api/booking/{id}` - Cancel booking
- `PUT /api/booking/{id}/status` - Change booking status
- `POST /api/booking/revisit` - Create revisit booking

### Payment Processing
- `POST /api/payment/create-intent` - Create payment intent
- `POST /api/payment/confirm` - Confirm payment
- `POST /api/payment/refund` - Process refund
- `GET /api/payment/{id}` - Get payment details

## Database Models

### Core Models
- **ApplicationUser** - Identity user with blocking capability
- **Patient** - Patient-specific information
- **Doctor** - Doctor profile and clinic settings
- **Booking** - Appointment bookings with status tracking
- **Payment** - Stripe payment integration
- **ClinicHour** - Doctor's working hours
- **DoctorVacation** - Doctor vacation periods

### Relationships
- One-to-One: ApplicationUser ↔ Patient/Doctor
- One-to-Many: Doctor ↔ Bookings, Patient ↔ Bookings
- One-to-One: Booking ↔ Payment (optional)

## Configuration

### Required Settings (appsettings.json)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Your SQL Server connection string"
  },
  "JwtSettings": {
    "SecretKey": "Your JWT secret key",
    "Issuer": "DoctorPatientSystem",
    "Audience": "DoctorPatientUsers",
    "ExpiryInMinutes": 60
  },
  "Stripe": {
    "PublishableKey": "Your Stripe publishable key",
    "SecretKey": "Your Stripe secret key"
  },
  "EmailSettings": {
    "SmtpServer": "smtp.gmail.com",
    "SmtpPort": 587,
    "SmtpUsername": "your_email@gmail.com",
    "SmtpPassword": "your_app_password",
    "FromEmail": "your_email@gmail.com",
    "FromName": "Doctor Patient System"
  }
}
```

## Key Features

### Security
- **Password requirements**: 8+ characters, uppercase, special character from (&$#@)
- **JWT token authentication** with role-based access
- **Input validation** and sanitization
- **SQL injection protection** via Entity Framework

### Business Logic
- **Single active booking** per patient
- **Slot conflict prevention**
- **Automatic booking cancellation** when patient is blocked
- **Payment required** for booking confirmation
- **Email notifications** for all status changes

### Data Validation
- **Remote validation** for email/phone uniqueness
- **Date/time validation** for bookings
- **File upload validation** for patient photos
- **Business rule enforcement** (advance booking limits, slot availability)

## Getting Started

1. **Configure database connection** in appsettings.json
2. **Set up Stripe keys** for payment processing
3. **Configure email settings** for notifications
4. **Run migrations**: `dotnet ef database update`
5. **Start the application**: `dotnet run`

The system will automatically:
- Create the database schema
- Seed the default doctor account
- Set up roles and permissions

## Default Credentials
- **Doctor Email**: `doctor@demo.com`
- **Doctor Password**: `123456`

## API Documentation
Once running, visit `/swagger` for interactive API documentation.

## Next Steps
This backend is ready for frontend integration. The frontend should implement:
- AdminLTE theme for UI
- FullCalendar for calendar view
- DataTables for listings
- SweetAlert for notifications
- Stripe Elements for payment processing
