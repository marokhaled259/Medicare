using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Interfaces;

namespace MediCare.Data.Repositories;
public sealed class DoctorRepository(ApplicationDbContext context) : GenericRepository<Doctor>(context), IDoctorRepository
{
    public IQueryable<Doctor> Bookable() => Query().Where(d => d.IsActive && d.User.IsActive &&
        d.ApprovalStatus == DoctorApprovalStatus.Approved && d.Specialization.IsActive);
}
public sealed class PatientRepository(ApplicationDbContext context) : GenericRepository<Patient>(context), IPatientRepository
{
    public IQueryable<Patient> ByUser(string userId) => Query().Where(p => p.UserId == userId);
}
public sealed class AppointmentRepository(ApplicationDbContext context) : GenericRepository<Appointment>(context), IAppointmentRepository
{
    public IQueryable<Appointment> ActiveForDoctor(int doctorId, DateOnly date) => Query().Where(a =>
        a.DoctorId == doctorId && a.AppointmentDate == date &&
        (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.InProgress));
}
public sealed class MedicalRecordRepository(ApplicationDbContext context) : GenericRepository<MedicalRecord>(context), IMedicalRecordRepository
{
    public IQueryable<MedicalRecord> ForPatient(int patientId) => Query().Where(r => r.Appointment.PatientId == patientId);
}
