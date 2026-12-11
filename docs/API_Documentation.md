# MediCare API Documentation

Live: https://medicare-system.runasp.net

## Conventions
- Authentication: ASP.NET Core Identity cookie (sign in through `POST /api/auth/login`).
- CSRF: get a token from `GET /api/security/csrf` and send it in the `RequestVerificationToken` header on POST, PUT and DELETE requests.
- Format: JSON, except document upload (`multipart/form-data`).
- Errors: 400 invalid request, 401 not signed in, 403 forbidden, 404 not found, 429 rate limited.
- Rate limits: account endpoints 12 per 5 min per IP, phone verification 5 per 10 min per user, chatbot 20 per 5 min.

## Authentication
| Method | Endpoint | Access | Description / Input |
|---|---|---|---|
| POST | /api/auth/register/patient | Public | fullName, email, phoneNumber, password, confirmPassword, dateOfBirth, gender, city?, address? |
| POST | /api/auth/register/doctor | Public | fullName, email, phoneNumber, password, confirmPassword, specializationId, licenseNumber, yearsOfExperience, consultationFee, clinicAddress, city, bio? |
| POST | /api/auth/login | Public | email, password, rememberMe |
| POST | /api/auth/logout | Signed in | Sign out |
| GET | /api/auth/me | Signed in | Current user |
| POST | /api/auth/forgot-password | Public | email |
| POST | /api/auth/reset-password | Public | email, token, newPassword, confirmPassword |
| POST | /api/auth/confirm-email | Public | userId, token |
| POST | /api/auth/resend-confirmation | Public | email |

## Security
| Method | Endpoint | Access | Description / Input |
|---|---|---|---|
| GET | /api/security/csrf | Public | Get CSRF token |
| POST | /api/security/phone/send | Signed in | Send phone verification code |
| POST | /api/security/phone/verify | Signed in | code (6 digits) |

## Doctors and certificates
| Method | Endpoint | Access | Description / Input |
|---|---|---|---|
| GET | /api/doctors/search | Public | Query: specializationId, city, searchTerm, availableDate, page, pageSize (max 100) |
| GET | /api/certificates/{id}/download | Doctor, Admin | Download a certificate |

## Medical records
| Method | Endpoint | Access | Description / Input |
|---|---|---|---|
| POST | /api/medical-records | Doctor | appointmentId, diagnosis, symptoms, treatmentNotes, notes, requiresFollowUp, followUpDate |
| PUT | /api/medical-records/{id} | Treating doctor | Update record |
| GET | /api/medical-records/{id} | Owner, Admin | Record with documents |
| GET | /api/medical-records/my-history | Patient | Own history |
| GET | /api/medical-records/patient/{patientId}/history | Authorized | Patient history |
| PUT | /api/medical-records/{id}/follow-up | Treating doctor | requiresFollowUp, followUpDate |
| GET | /api/medical-records/follow-ups | Authorized | Upcoming follow-ups |
| POST | /api/medical-records/{id}/documents | Treating doctor, patient | Form: file, title, description, documentType (PDF/JPG/PNG, 10 MB) |
| GET | /api/medical-records/documents/{documentId}/download | Owner, Admin | Download document |

## Prescriptions
| Method | Endpoint | Access | Description / Input |
|---|---|---|---|
| POST | /api/prescriptions | Treating doctor | medicalRecordId, notes?, items[medicationName, dosage, frequency, duration, instructions?] |
| GET | /api/prescriptions/{id} | Authorized | Prescription details |
| GET | /api/prescriptions/record/{medicalRecordId} | Authorized | By medical record |
| GET | /api/prescriptions/my-history | Patient | Own prescriptions |
| GET | /api/prescriptions/patient/{patientId}/history | Authorized | Patient prescriptions |
| POST | /api/prescriptions/{id}/items | Doctor | Add medicine |
| PUT | /api/prescriptions/{id}/items/{itemId} | Doctor | Update medicine |
| DELETE | /api/prescriptions/{id}/items/{itemId} | Doctor | Remove medicine (at least one must remain) |
| PUT | /api/prescriptions/{id}/deactivate | Doctor | Deactivate |
| GET | /api/prescriptions/{id}/pdf | Authorized | Download PDF |

## Notifications
| Method | Endpoint | Access | Description / Input |
|---|---|---|---|
| GET | /api/notifications | Signed in | Query: unreadOnly, page, pageSize |
| GET | /api/notifications/unread-count | Signed in | Unread count |
| PUT | /api/notifications/{id}/read | Signed in | Mark one as read |
| PUT | /api/notifications/read-all | Signed in | Mark all as read |
| GET | /api/notifications/preferences | Signed in | Get preferences |
| PUT | /api/notifications/preferences | Signed in | enableInApp, enableEmail, enableSMS, enableAppointmentReminders, enableAppointmentUpdates, enableMedicalUpdates, enableGeneralNotifications |
| POST | /api/notifications/retry-failed | Admin | Retry failed deliveries |

## AJAX endpoints used by pages
| Method | Endpoint | Access | Description / Input |
|---|---|---|---|
| GET | /Booking/Slots | Patient | Query: doctorId, date |
| POST | /Booking/Confirm | Patient | doctorId, date, time, telehealth, reason? |
| GET | /DoctorCalendar/Events | Doctor | Query: start, end |
| POST | /Chatbot/SendMessage | CSRF token | message, history |
| WebSocket | /hubs/notifications | Signed in | SignalR real-time notifications |
