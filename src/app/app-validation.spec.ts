import { App } from './app';
import { RegisterRequest } from './services/auth';
import { Department } from './services/department';

const emptyRegistration: RegisterRequest = {
  fullName: '',
  employeeId: '',
  department: '',
  email: '',
  username: '',
  password: '',
  confirmPassword: ''
};

function createValidationTarget(): App {
  const component = Object.create(App.prototype) as App;
  component.registrationForm = { ...emptyRegistration };
  component.registrationFieldErrors = {};
  component.departments = [
    {
      departmentId: 1,
      departmentName: 'Computer Applications',
      departmentCode: 'MCA',
      description: null,
      buildings: []
    } satisfies Department
  ];
  return component;
}

function validRegistration(): RegisterRequest {
  return {
    fullName: 'Asha Iyer',
    employeeId: 'EMP-100',
    department: 'Computer Applications',
    email: 'asha@example.edu',
    username: 'ashaiyer',
    password: 'StrongPass1!',
    confirmPassword: 'StrongPass1!'
  };
}

describe('registration and maintenance validation', () => {
  it('rejects empty and invalid registration values, then accepts valid details', () => {
    const app = createValidationTarget();
    expect(app.isRegistrationValid()).toBe(false);

    app.registrationForm = validRegistration();
    expect(app.isRegistrationValid()).toBe(true);

    for (const email of ['abc', 'test@', 'user.com']) {
      app.registrationForm.email = email;
      expect(app.isRegistrationValid()).toBe(false);
      app.registrationForm = validRegistration();
    }

    app.registrationForm.fullName = '12345';
    expect(app.isRegistrationValid()).toBe(false);
    app.registrationForm = validRegistration();

    app.registrationForm.employeeId = '   ';
    expect(app.isRegistrationValid()).toBe(false);
    app.registrationForm = validRegistration();

    app.registrationForm.department = 'Unregistered Department';
    expect(app.isRegistrationValid()).toBe(false);
    app.registrationForm = validRegistration();

    app.registrationForm.username = '  ';
    expect(app.isRegistrationValid()).toBe(false);
  });

  it('rejects weak passwords and mismatched confirmations', () => {
    const app = createValidationTarget();
    app.registrationForm = validRegistration();
    app.registrationForm.password = 'weakpass';
    app.registrationForm.confirmPassword = 'weakpass';
    expect(app.isRegistrationValid()).toBe(false);

    app.registrationForm = validRegistration();
    app.registrationForm.confirmPassword = 'Different1!';
    expect(app.isRegistrationValid()).toBe(false);
  });

  it('blocks server-reported duplicate values until the field is corrected', () => {
    const app = createValidationTarget();
    app.registrationForm = validRegistration();

    for (const field of ['email', 'employeeid', 'username']) {
      app.registrationFieldErrors[field] = 'This value is already registered.';
      expect(app.isRegistrationValid()).toBe(false);

      app.clearRegistrationFieldError(field);
      expect(app.isRegistrationValid()).toBe(true);
    }
  });

  it('accepts today and tomorrow but rejects yesterday for maintenance', () => {
    const app = createValidationTarget();
    const today = app.minimumMaintenanceDate;
    const dateAtOffset = (offset: number): string => {
      const date = new Date(`${today}T12:00:00`);
      date.setDate(date.getDate() + offset);
      return [
        date.getFullYear(),
        String(date.getMonth() + 1).padStart(2, '0'),
        String(date.getDate()).padStart(2, '0')
      ].join('-');
    };

    expect(app.isMaintenanceDateAllowed(dateAtOffset(-1))).toBe(false);
    expect(app.isMaintenanceDateAllowed(today)).toBe(true);
    expect(app.isMaintenanceDateAllowed(dateAtOffset(1))).toBe(true);
    expect(app.isMaintenanceDateAllowed('')).toBe(false);
  });
});
