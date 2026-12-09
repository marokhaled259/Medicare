INSERT INTO Appointments (DoctorId, PatientId, AppointmentDate, StartTime, EndTime, ConsultationFee, Status, Type, Reason, CreatedAt)
VALUES ((SELECT TOP 1 DoctorId FROM Doctors ORDER BY DoctorId), (SELECT TOP 1 PatientId FROM Patients ORDER BY PatientId), CAST(GETDATE() AS date), '10:00', '10:30', 300, 0, 0, 'Checkup', GETUTCDATE());
SELECT AppointmentId, DoctorId, PatientId FROM Appointments;