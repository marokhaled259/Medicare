using MediCare.Data.Entities;
namespace MediCare.Data.Interfaces;
public interface IDoctorRepository : IGenericRepository<Doctor>
{
    IQueryable<Doctor> Bookable();
}
public interface IPatientRepository : IGenericRepository<Patient>
{
    IQueryable<Patient> ByUser(string userId);
}
public interface IAppointmentRepository : IGenericRepository<Appointment>
{
    IQueryable<Appointment> ActiveForDoctor(int doctorId, DateOnly date);
}
public interface IMedicalRecordRepository : IGenericRepository<MedicalRecord>
{
    IQueryable<MedicalRecord> ForPatient(int patientId);
}
