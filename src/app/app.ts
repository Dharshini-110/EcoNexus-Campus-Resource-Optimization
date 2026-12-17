import {
  Alert,
  AlertService
} from './services/alert';
import {
  EnergyRecord,
  EnergyRecordService
} from './services/energy-record';
import {
  EnergyOptimizationService,
  EnergyOptimizationSummary
} from './services/energy-optimization';
import { finalize, Subscription } from 'rxjs';

import {
  Component,
  signal,
  AfterViewInit,
  OnInit,
  OnDestroy,
  ViewChild,
  ElementRef,
  ChangeDetectorRef
} from '@angular/core';

import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';

import Chart from 'chart.js/auto';

import {
  Department,
  DepartmentService
} from './services/department';

import {
  Room,
  RoomOccupant,
  RoomOccupantRequest,
  RoomOccupantRoster,
  RoomService
} from './services/room';

import {
  Equipment,
  EquipmentRequest,
  EquipmentService
} from './services/equipment';
import {
  AuthService,
  ManagedUser,
  RegistrationRequest,
  RegisterRequest,
  UserRole
} from './services/auth';
import {
  ReallocationOption,
  RoomReallocation,
  RoomReallocationService
} from './services/room-reallocation';
import {
  CreateMaintenanceReport,
  MaintenanceReport,
  MaintenanceService,
  MaintenanceStatus
} from './services/maintenance';


@Component({
  selector: 'app-root',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule
  ],
  templateUrl: './app.html',
  styleUrl: './app.css'
})

export class App implements AfterViewInit, OnInit, OnDestroy {

  constructor(
    private departmentService: DepartmentService,
    private roomService: RoomService,
    private equipmentService: EquipmentService,
    private energyRecordService: EnergyRecordService,
    private energyOptimizationService: EnergyOptimizationService,
    private alertService: AlertService,
    private authService: AuthService,
    private roomReallocationService: RoomReallocationService,
    private maintenanceService: MaintenanceService,
    private cdr: ChangeDetectorRef
  ) {}


  // =====================================================
  // APPLICATION TITLE
  // =====================================================

  protected readonly title = signal('EcoNexus');


  // =====================================================
  // NAVIGATION
  // =====================================================

  selectedSection: string = 'home';

  isAuthenticated = false;
  loginEmail = '';
  loginPassword = '';
  selectedRole: 'Administrator' | 'Facility Manager' = 'Administrator';
  loginError = '';
  currentUserRole: 'Administrator' | 'Facility Manager' = 'Administrator';
  currentUserName = '';
  registrationRole: UserRole = 'Facility Manager';
  authMessage = '';
  authError = '';
  authBusy = false;
  registrationSubmitted = false;
  registrationFieldErrors: Record<string, string> = {};
  setupKey = '';
  resetToken = new URLSearchParams(window.location.search).get('token') ?? '';
  registrationForm: RegisterRequest = {
    fullName: '',
    employeeId: '',
    department: '',
    email: '',
    username: '',
    password: '',
    confirmPassword: ''
  };
  registrationRequests: RegistrationRequest[] = [];
  managedUsers: ManagedUser[] = [];
  newOwnerId = 0;
  userManagementError = '';
  userManagementMessage = '';

  login(): void {
    this.loginError = '';
    this.authBusy = true;
    this.authService.login(this.loginEmail.trim(), this.loginPassword).pipe(
      finalize(() => {
        this.authBusy = false;
        this.cdr.detectChanges();
      })
    ).subscribe({
      next: user => {
        if (user.role !== this.selectedRole) {
          this.authService.logout();
          this.loginError = `This account is registered as ${user.role}. Select that role and try again.`;
          return;
        }

        this.currentUserRole = user.role;
        this.currentUserName = user.fullName;
        this.isAuthenticated = true;
        this.loginPassword = '';
        this.selectedSection = 'dashboard';
        this.loadDepartments();
        this.loadRooms();
        this.loadEquipment();
        this.loadEnergyRecords();
        this.loadEnergyOptimization();
        this.loadMaintenanceReports();
        this.loadAlerts();
      },
      error: (error: HttpErrorResponse) => {
        this.loginError = this.getAuthError(error, 'Sign in failed. Check your credentials and backend connection.');
      }
    });
  }

  logout(): void {
    this.authService.logout();
    this.isAuthenticated = false;
    this.loginEmail = '';
    this.loginPassword = '';
    this.selectedRole = 'Administrator';
    this.loginError = '';
    this.currentUserName = '';
    this.selectedSection = 'home';
  }

  startRegistration(role: UserRole): void {
    this.registrationRole = role;
    this.loadDepartments();
    this.registrationForm = {
      fullName: '',
      employeeId: '',
      department: '',
      email: '',
      username: '',
      password: '',
      confirmPassword: ''
    };
    this.authMessage = '';
    this.authError = '';
    this.registrationSubmitted = false;
    this.registrationFieldErrors = {};
    this.selectedSection = role === 'Administrator'
      ? 'register-administrator'
      : 'register-facility-manager';
  }

  submitRegistration(): void {
    this.registrationSubmitted = true;
    this.authMessage = '';
    this.authError = '';
    if (this.authBusy || !this.isRegistrationValid()) {
      return;
    }

    this.registrationFieldErrors = {};
    this.authBusy = true;
    const request: RegisterRequest = {
      ...this.registrationForm,
      fullName: this.registrationForm.fullName.trim().replace(/\s+/g, ' '),
      employeeId: this.registrationForm.employeeId.trim(),
      department: this.registrationForm.department.trim(),
      email: this.registrationForm.email.trim(),
      username: this.registrationForm.username.trim()
    };
    this.authService.register(this.registrationRole, request).pipe(
      finalize(() => {
        this.authBusy = false;
        this.cdr.detectChanges();
      })
    ).subscribe({
      next: response => {
        this.authMessage = response.message;
        this.registrationForm.password = '';
        this.registrationForm.confirmPassword = '';
      },
      error: (error: HttpErrorResponse) => {
        this.setRegistrationApiErrors(
          error,
          'Registration could not be submitted.'
        );
      }
    });
  }

  isRegistrationValid(): boolean {
    const name = this.registrationForm.fullName.trim();
    const email = this.registrationForm.email.trim();
    const username = this.registrationForm.username.trim();
    const password = this.registrationForm.password;
    const department = this.registrationForm.department.trim();

    return Object.keys(this.registrationFieldErrors).length === 0 &&
      /^[\p{L}\p{M}]+(?:[ .'\u2019-][\p{L}\p{M}]+)*$/u.test(name) &&
      this.registrationForm.employeeId.trim().length > 0 &&
      this.departments.some(item =>
        item.departmentName.toLowerCase() === department.toLowerCase()) &&
      /^[^\s@]+@(?:[^\s@.]+\.)+[^\s@.]{2,}$/.test(email) &&
      username.length >= 3 &&
      this.isRegistrationPasswordValid(password) &&
      this.registrationForm.confirmPassword.length > 0 &&
      this.registrationForm.confirmPassword === password;
  }

  isRegistrationPasswordValid(value: string): boolean {
    return value.length >= 8 &&
      /\p{Lu}/u.test(value) &&
      /\p{Ll}/u.test(value) &&
      /\p{Nd}/u.test(value) &&
      /[^\p{L}\p{N}]/u.test(value);
  }

  isRegistrationNameValid(value: string): boolean {
    const normalized = value.trim().replace(/\s+/g, ' ');
    return /^[\p{L}\p{M}]+(?:[ .'\u2019-][\p{L}\p{M}]+)*$/u.test(normalized);
  }

  isMaintenanceDateAllowed(value: string): boolean {
    return /^\d{4}-\d{2}-\d{2}$/.test(value) &&
      value >= this.minimumMaintenanceDate;
  }

  clearRegistrationFieldError(field: string): void {
    delete this.registrationFieldErrors[field.toLowerCase()];
  }

  private setRegistrationApiErrors(
    error: HttpErrorResponse,
    fallback: string
  ): void {
    const fieldErrors = error.error?.errors as
      | Record<string, string[] | string>
      | undefined;

    if (fieldErrors) {
      for (const [field, messages] of Object.entries(fieldErrors)) {
        this.registrationFieldErrors[field.toLowerCase()] =
          Array.isArray(messages) ? messages.join(' ') : messages;
      }
    }

    this.authError = Object.keys(this.registrationFieldErrors).length === 0
      ? this.getAuthError(error, fallback)
      : '';
  }

  bootstrapAdministrator(): void {
    this.authMessage = '';
    this.authError = '';
    this.authBusy = true;
    this.authService.bootstrapAdministrator({
      ...this.registrationForm,
      setupKey: this.setupKey
    }).pipe(
      finalize(() => {
        this.authBusy = false;
        this.cdr.detectChanges();
      })
    ).subscribe({
      next: response => {
        this.authMessage = response.message;
        this.setupKey = '';
        this.registrationForm.password = '';
        this.registrationForm.confirmPassword = '';
      },
      error: (error: HttpErrorResponse) => {
        this.authError = this.getAuthError(error, 'Administrator bootstrap failed.');
      }
    });
  }

  sendPasswordReset(): void {
    this.authMessage = '';
    this.authError = '';
    this.authBusy = true;
    this.authService.forgotPassword(this.loginEmail.trim()).pipe(
      finalize(() => {
        this.authBusy = false;
        this.cdr.detectChanges();
      })
    ).subscribe({
      next: response => this.authMessage = response.message,
      error: (error: HttpErrorResponse) => {
        this.authError = this.getAuthError(error, 'Unable to request a password reset.');
      }
    });
  }

  submitPasswordReset(): void {
    this.authMessage = '';
    this.authError = '';
    this.authBusy = true;
    this.authService.resetPassword(
      this.resetToken,
      this.registrationForm.password,
      this.registrationForm.confirmPassword
    ).pipe(
      finalize(() => {
        this.authBusy = false;
        this.cdr.detectChanges();
      })
    ).subscribe({
      next: response => {
        this.authMessage = response.message;
        this.registrationForm.password = '';
        this.registrationForm.confirmPassword = '';
      },
      error: (error: HttpErrorResponse) => {
        this.authError = this.getAuthError(error, 'Password reset failed.');
      }
    });
  }

  private getAuthError(error: HttpErrorResponse, fallback: string): string {
    if (typeof error.error === 'string') {
      return error.error;
    }

    return error.error?.message ?? error.error?.title ?? fallback;
  }

  get minimumMaintenanceDate(): string {
    const now = new Date();
    const month = String(now.getMonth() + 1).padStart(2, '0');
    const day = String(now.getDate()).padStart(2, '0');
    return `${now.getFullYear()}-${month}-${day}`;
  }

  loadRegistrationRequests(): void {
    this.authService.getRegistrationRequests().subscribe({
      next: requests => this.registrationRequests = requests,
      error: error => {
        console.error('Registration requests loading error:', error);
        this.userManagementError = this.getAuthError(
          error,
          'Unable to load registration requests.'
        );
      }
    });
  }

  loadUsers(): void {
    this.authService.getUsers().subscribe({
      next: users => this.managedUsers = users,
      error: error => {
        console.error('User loading error:', error);
        this.userManagementError = this.getAuthError(error, 'Unable to load users.');
      }
    });
  }

  reviewRegistration(request: RegistrationRequest, approve: boolean): void {
    const rejectionReason = approve ? undefined : prompt('Reason for rejection:') ?? undefined;
    this.userManagementError = '';
    this.authService.reviewRegistration(
      request.registrationRequestId,
      approve,
      rejectionReason
    ).subscribe({
      next: response => {
        this.userManagementMessage = response.message;
        this.loadRegistrationRequests();
        this.loadUsers();
      },
      error: error => {
        this.userManagementError = this.getAuthError(error, 'Unable to review this registration.');
        this.loadRegistrationRequests();
        this.loadUsers();
      }
    });
  }

  toggleAccount(user: ManagedUser): void {
    this.userManagementError = '';
    this.authService.setAccountActivation(user.appUserId, !user.isActive).subscribe({
      next: () => {
        this.userManagementMessage = `Account ${user.isActive ? 'deactivated' : 'activated'}; notification email sent.`;
        this.loadUsers();
      },
      error: error => {
        this.userManagementError = this.getAuthError(error, 'Unable to update account status.');
        this.loadUsers();
      }
    });
  }

  transferOwnership(): void {
    this.userManagementError = '';
    this.userManagementMessage = '';
    this.authService.transferOwnership(Number(this.newOwnerId)).subscribe({
      next: response => {
        this.userManagementMessage = response.message;
        this.loadUsers();
        const user = this.authService.currentUser;
        if (user) {
          this.authService.logout();
          this.isAuthenticated = false;
          this.currentUserName = '';
          this.selectedSection = 'login';
        }
      },
      error: error => {
        this.userManagementError = this.getAuthError(error, 'Unable to transfer administrator ownership.');
      }
    });
  }

  getSectionTitle(): string {

    const titles: Record<string, string> = {
      home: 'Welcome',
      dashboard: 'Overview',
      energy: 'Energy Intelligence',
      lighting: 'Equipment Management',
      rooms: 'Space Management',
      departments: 'Departments',
      analytics: 'Performance Insights',
      alerts: 'Alerts & Maintenance',
      maintenance: 'Maintenance Management',
      settings: 'Workspace Settings',
      users: 'User Management'
    };

    return titles[this.selectedSection] ?? 'EcoNexus';
  }

  // Status displayed in the top-right header.
  getDashboardStatus(): string {
    if (
      this.departmentError ||
      this.roomError ||
      this.equipmentError ||
      this.energyRecordsError ||
      this.maintenanceError
    ) {
      return 'Attention required';
    }

    return 'System ready';
  }


  isAdministrator(): boolean {
    return this.currentUserRole === 'Administrator';
  }

  isFacilityManager(): boolean {
    return this.currentUserRole === 'Facility Manager';
  }

  isPrimaryAdministrator(): boolean {
    return this.authService.currentUser?.isPrimaryAdministrator === true;
  }

  canAccessSection(section: string): boolean {
    const facilityManagerSections = ['dashboard', 'energy', 'lighting', 'rooms', 'analytics', 'alerts', 'maintenance'];
    if (section === 'users') {
      return this.isAdministrator();
    }
    return this.isAdministrator() || facilityManagerSections.includes(section);
  }

  getCurrentUserName(): string {
    return this.currentUserName || (this.isAdministrator() ? 'Administrator' : 'Facility Manager');
  }

  getDashboardHeading(): string {
    return this.isAdministrator() ? 'Administration Overview' : 'Operations Overview';
  }

  getDashboardDescription(): string {
    return this.isAdministrator()
      ? 'Manage campus resources, departments, users and system-wide performance.'
      : 'Monitor daily campus operations, equipment, room occupancy and maintenance.';
  }

  showSection(section: string): void {

    if (!this.isAuthenticated) {
      this.selectedSection = [
        'login',
        'register-administrator',
        'register-facility-manager',
        'bootstrap',
        'forgot-password',
        'reset-password'
      ].includes(section) ? section : 'home';
      return;
    }

    if (!this.canAccessSection(section)) {
      this.selectedSection = 'dashboard';
      this.loginError = 'Access denied. Your role does not have permission to open that section.';
      return;
    }

    this.selectedSection = section;

    switch (section) {

      case 'dashboard':
        this.loadDepartments();
        this.loadRooms();
        this.loadEquipment();
        this.loadEnergyRecords();
        this.loadEnergyOptimization();
        this.loadMaintenanceReports();
        break;

      case 'departments':
        this.loadDepartments();
        break;

      case 'rooms':
        this.loadDepartments();
        this.loadRooms();
        break;

      case 'lighting':
        this.loadRooms();
        this.loadEquipment();
        break;

      case 'energy':
  this.loadEquipment();
  this.loadEnergyRecords();
  this.loadEnergyOptimization();
  this.cdr.detectChanges();
  setTimeout(() => this.createEnergyChart(), 150);
  break;

      case 'analytics':
        this.loadDepartments();
        this.loadRooms();
        this.loadEnergyRecords();
        this.loadEnergyOptimization();
        this.updateAnalytics();
        break;

      case 'alerts':
        this.loadEquipment();
        this.loadAlerts();
        break;

      case 'maintenance':
        this.loadEquipment();
        this.loadMaintenanceReports();
        break;

      case 'users':
        this.loadRegistrationRequests();
        this.loadUsers();
        break;
    }

    this.cdr.detectChanges();
  }


  // =====================================================
  // DEPARTMENT MANAGEMENT
  // =====================================================

  departments: Department[] = [];

  departmentSearch = '';

  departmentsLoading = false;

  departmentError = '';

  private departmentSubscription?: Subscription;


  // SEARCH AND SORT DEPARTMENTS

  get filteredDepartments(): Department[] {

    const query = this.departmentSearch.trim().toLowerCase();

    return [...this.departments]

      .sort((a, b) =>
        Number(a.departmentId) - Number(b.departmentId)
      )

      .filter(department =>
        !query ||
        `${department.departmentName}
          ${department.departmentCode}
          ${department.description ?? ''}`
          .toLowerCase()
          .includes(query)
      );

  }


  // LOAD DEPARTMENTS FROM DATABASE

  loadDepartments(): void {

    this.departmentSubscription?.unsubscribe();

    this.departmentsLoading = true;

    this.departmentError = '';

    this.departmentSubscription =
      this.departmentService
        .getDepartments()
        .pipe(

          finalize(() => {

            this.departmentsLoading = false;

            this.cdr.detectChanges();

          })

        )
        .subscribe({

          next: (data: Department[]) => {

            this.departments = Array.isArray(data)

              ? [...data].sort(
                  (a, b) =>
                    Number(a.departmentId) -
                    Number(b.departmentId)
                )

              : [];

            this.cdr.detectChanges();

          },

          error: (error: HttpErrorResponse) => {

            console.error(
              'Department API error:',
              error
            );

            this.departmentError =
              'Unable to load departments. Check the backend connection.';

            this.cdr.detectChanges();

          }

        });

  }


  // GET BUILDING COUNT

  getBuildingCount(department: Department): number {

    return department.buildings?.length ?? 0;

  }


  // =====================================================
  // ROOM MANAGEMENT
  // =====================================================

  rooms: Room[] = [];

  roomSearch = '';

  roomStatusFilter: 'All' | 'Occupied' | 'Available' = 'All';

  setRoomStatusFilter(status: 'All' | 'Occupied' | 'Available'): void {
    this.roomStatusFilter = status;
  }


  get filteredRooms(): Room[] {

    const query = this.roomSearch.trim().toLowerCase();

    return this.rooms.filter(room => {

      const matchesText = !query ||
        `${room.roomName} ${room.roomType} ${room.buildingName ?? ''} ${room.departmentName ?? ''}`
          .toLowerCase()
          .includes(query);

      const matchesStatus =
        this.roomStatusFilter === 'All' ||
        (this.roomStatusFilter === 'Occupied' && this.isRoomOccupied(room)) ||
        (this.roomStatusFilter === 'Available' && !this.isRoomOccupied(room));

      return matchesText && matchesStatus;

    });

  }


  roomsLoading = false;

  roomError = '';

  roomMessage = '';

  editingRoomId: number | null = null;

  private roomSubscription?: Subscription;


  roomForm = {
    roomName: '',
    roomType: 'Classroom',
    capacity: 60,
    currentOccupancy: 0,
    buildingId: 1,
    departmentId: 0
  };

  occupancyUpdates: Record<number, number> = {};
  selectedReallocationRoomId: number | null = null;
  reallocationOptions: ReallocationOption[] = [];
  reallocationRequests: RoomReallocation[] = [];
  reallocationTargetRoomId = 0;
  reallocationReason = '';
  reallocationLoading = false;
  reallocationError = '';
  reallocationMessage = '';
  selectedOccupantRoomId: number | null = null;
  occupantRoster?: RoomOccupantRoster;
  occupantLoading = false;
  occupantSaving = false;
  occupantError = '';
  occupantMessage = '';
  occupantForm: RoomOccupantRequest = {
    fullName: '',
    campusId: '',
    department: ''
  };

  showSpaces(status: 'Occupied' | 'Available'): void {
    this.roomStatusFilter = status;
    this.showSection('rooms');
  }

  getRoomOccupancy(room: Room): number {
    return Number(room.currentOccupancy ?? (room.isOccupied ? 1 : 0));
  }

  isRoomOccupied(room: Room): boolean {
    return this.getRoomOccupancy(room) > 0;
  }


  loadRooms(): void {

    this.roomSubscription?.unsubscribe();

    this.roomsLoading = true;

    this.roomError = '';

    this.roomSubscription =
      this.roomService
        .getRooms()
        .pipe(

          finalize(() => {

            this.roomsLoading = false;

            this.cdr.detectChanges();

          })

        )
        .subscribe({

          next: (data: Room[]) => {

            this.rooms =
              Array.isArray(data) ? [...data] : [];

            this.occupancyUpdates = Object.fromEntries(
              this.rooms.map(room => [
                room.roomId,
                this.getRoomOccupancy(room)
              ])
            );

            this.roomsOccupied =
              this.getOccupiedRoomCount();

            this.cdr.detectChanges();

          },

          error: (error: HttpErrorResponse) => {

            console.error('Room API error:', error);

            this.roomError =
              'Unable to load rooms. Check whether the backend is running.';

            this.cdr.detectChanges();

          }

        });

  }


  saveRoom(): void {

    if (!this.isAdministrator()) { this.roomError = 'Access denied. Only an Administrator can create or edit campus spaces.'; return; }

    this.roomError = '';
    this.roomMessage = '';

    if (!this.roomForm.roomName.trim()) {

      this.roomError = 'Please enter a room name.';
      return;

    }

    if (
      Number(this.roomForm.capacity) < 1 ||
      !Number.isInteger(Number(this.roomForm.capacity))
    ) {

      this.roomError = 'Enter a valid room capacity.';
      return;

    }

    if (
      !Number.isInteger(Number(this.roomForm.currentOccupancy)) ||
      Number(this.roomForm.currentOccupancy) < 0 ||
      Number(this.roomForm.currentOccupancy) > Number(this.roomForm.capacity)
    ) {
      this.roomError = 'Current occupancy must be between zero and room capacity.';
      return;
    }

    if (
      Number(this.roomForm.buildingId) < 1 ||
      !Number.isInteger(Number(this.roomForm.buildingId))
    ) {

      this.roomError = 'Enter a valid Building ID.';
      return;

    }

    if (!this.departments.some(
      department =>
        department.departmentId === Number(this.roomForm.departmentId)
    )) {
      this.roomError = 'Select a registered department.';
      return;
    }


    const request = {

      roomName: this.roomForm.roomName.trim(),

      roomType: this.roomForm.roomType,

      capacity: Number(this.roomForm.capacity),

      currentOccupancy: Number(this.roomForm.currentOccupancy),

      isOccupied: Number(this.roomForm.currentOccupancy) > 0,

      buildingId: Number(this.roomForm.buildingId),

      departmentId: Number(this.roomForm.departmentId)

    };


    const operation =
      this.editingRoomId !== null

        ? this.roomService.updateRoom(
            this.editingRoomId,
            request
          )

        : this.roomService.addRoom(request);


    operation.subscribe({

      next: () => {

        this.roomMessage =
          this.editingRoomId !== null
            ? 'Room updated successfully.'
            : 'Room added successfully.';

        this.resetRoomForm();

        this.loadRooms();
        this.loadReallocationRequests();

      },

      error: (error: HttpErrorResponse) => {

        console.error('Room save error:', error);

        this.roomError =
          error.error?.message ||
          'Unable to save room. Check the entered details.';

        this.cdr.detectChanges();

      }

    });

  }


  editRoom(room: Room): void {
    if (!this.isAdministrator()) { this.roomError = 'Access denied. Only an Administrator can edit campus spaces.'; return; }
    this.editingRoomId = room.roomId;
    this.roomMessage = '';
    this.roomError = '';

    this.roomForm = {
      roomName: room.roomName,
      roomType: room.roomType,
      capacity: room.capacity,
      currentOccupancy: this.getRoomOccupancy(room),
      buildingId: room.buildingId,
      departmentId: room.departmentId
    };
  }

  resetRoomForm(): void {
    this.editingRoomId = null;
    this.roomForm = {
      roomName: '',
      roomType: 'Classroom',
      capacity: 60,
      currentOccupancy: 0,
      buildingId: 1,
      departmentId: 0
    };
  }


  deleteRoom(roomId: number): void {
    if (!this.isAdministrator()) { this.roomError = 'Access denied. Only an Administrator can delete campus spaces.'; return; }
    const room = this.rooms.find(item => Number(item.roomId) === Number(roomId));
    if (!room) {
      this.roomError = 'Room not found.';
      return;
    }

    if (!confirm(`Are you sure you want to delete ${room.roomName}?`)) {
      return;
    }

    this.roomError = '';
    this.roomMessage = '';

    this.roomService.deleteRoom(roomId).subscribe({
      next: () => {
        this.roomMessage = 'Room deleted successfully.';
        this.loadRooms();
      },
      error: (error: HttpErrorResponse) => {
        console.error('Room delete error:', error);
        this.roomError = error.error?.message || 'Unable to delete room. It may be linked to existing equipment or records.';
        this.cdr.detectChanges();
      }
    });
  }


  // =====================================================
  // ROOM STATISTICS
  // =====================================================

  roomsOccupied = 0;

  getOccupiedRoomCount(): number {

    return this.rooms.filter(
      room => this.isRoomOccupied(room)
    ).length;

  }


  getAvailableRoomCount(): number {

    return this.rooms.filter(
      room => !this.isRoomOccupied(room)
    ).length;

  }


  getRoomOccupancyPercentage(): number {
    if (this.rooms.length === 0) {
      return 0;
    }

    return Math.round((this.getOccupiedRoomCount() / this.rooms.length) * 100);
  }


  getTotalRoomCapacity(): number {

    return this.rooms.reduce(
      (total, room) =>
        total + Number(room.capacity || 0),
      0
    );

  }

  getTotalCurrentOccupancy(): number {
    return this.rooms.reduce(
      (total, room) => total + this.getRoomOccupancy(room),
      0
    );
  }

  updateRoomOccupancy(room: Room): void {
    const currentOccupancy = Number(
      this.occupancyUpdates[room.roomId] ?? this.getRoomOccupancy(room)
    );
    if (
      !Number.isInteger(currentOccupancy) ||
      currentOccupancy < 0 ||
      currentOccupancy > room.capacity
    ) {
      this.roomError = `Occupancy for ${room.roomName} must be between zero and its capacity (${room.capacity}).`;
      return;
    }

    this.roomError = '';
    this.roomMessage = '';
    this.roomService.updateOccupancy(room.roomId, currentOccupancy).subscribe({
      next: () => {
        this.roomMessage = `Occupancy updated for ${room.roomName}.`;
        this.loadRooms();
      },
      error: (error: HttpErrorResponse) => {
        this.roomError = error.error?.message ?? 'Unable to update room occupancy.';
        this.cdr.detectChanges();
      }
    });
  }

  manageRoomOccupants(room: Room): void {
    this.selectedOccupantRoomId = room.roomId;
    this.occupantRoster = undefined;
    this.occupantError = '';
    this.occupantMessage = '';
    this.occupantForm = { fullName: '', campusId: '', department: '' };
    this.occupantLoading = true;

    this.roomService.getOccupants(room.roomId).pipe(
      finalize(() => {
        this.occupantLoading = false;
        this.cdr.detectChanges();
      })
    ).subscribe({
      next: roster => this.occupantRoster = roster,
      error: (error: HttpErrorResponse) => {
        console.error('Room occupant loading error:', error);
        this.occupantError = error.error?.message
          ?? 'Unable to load occupant details.';
      }
    });
  }

  closeRoomOccupants(): void {
    this.selectedOccupantRoomId = null;
    this.occupantRoster = undefined;
    this.occupantError = '';
    this.occupantMessage = '';
  }

  saveRoomOccupant(room: Room): void {
    this.occupantError = '';
    this.occupantMessage = '';
    const occupant: RoomOccupantRequest = {
      fullName: this.occupantForm.fullName.trim(),
      campusId: this.occupantForm.campusId.trim(),
      department: this.occupantForm.department.trim()
    };

    if (!occupant.fullName || !occupant.campusId || !occupant.department) {
      this.occupantError =
        'Enter the occupant name, campus ID, and department.';
      return;
    }

    this.occupantSaving = true;
    this.roomService.addOccupant(room.roomId, occupant).pipe(
      finalize(() => {
        this.occupantSaving = false;
        this.cdr.detectChanges();
      })
    ).subscribe({
      next: () => {
        this.occupantForm = {
          fullName: '',
          campusId: '',
          department: ''
        };
        this.manageRoomOccupants(room);
        this.occupantMessage = 'Occupant details saved.';
        this.loadRooms();
      },
      error: (error: HttpErrorResponse) => {
        console.error('Room occupant save error:', error);
        this.occupantError = error.error?.message
          ?? 'Unable to save occupant details.';
      }
    });
  }

  markOccupantDeparted(room: Room, occupant: RoomOccupant): void {
    if (!confirm(`Mark ${occupant.fullName} as departed from ${room.roomName}?`)) {
      return;
    }

    this.occupantError = '';
    this.occupantMessage = '';
    this.roomService.markOccupantDeparted(
      room.roomId,
      occupant.roomOccupantId
    ).subscribe({
      next: () => {
        this.manageRoomOccupants(room);
        this.occupantMessage = `${occupant.fullName} marked as departed.`;
        this.loadRooms();
      },
      error: (error: HttpErrorResponse) => {
        console.error('Room occupant departure error:', error);
        this.occupantError = error.error?.message
          ?? 'Unable to update occupant status.';
      }
    });
  }

  loadReallocationOptions(room: Room): void {
    this.selectedReallocationRoomId = room.roomId;
    this.reallocationOptions = [];
    this.reallocationTargetRoomId = 0;
    this.reallocationReason = '';
    this.reallocationError = '';
    this.reallocationMessage = '';
    this.reallocationLoading = true;
    this.roomReallocationService.getOptions(room.roomId).pipe(
      finalize(() => {
        this.reallocationLoading = false;
        this.cdr.detectChanges();
      })
    ).subscribe({
      next: options => this.reallocationOptions = options,
      error: error => {
        console.error('Room reallocation suggestions error:', error);
        this.reallocationError = error.error?.message
          ?? 'Unable to load alternative rooms.';
      }
    });
  }

  submitReallocationRequest(): void {
    if (!this.selectedReallocationRoomId ||
        !this.reallocationTargetRoomId ||
        !this.reallocationReason.trim()) {
      this.reallocationError = 'Choose a destination room and enter a reason.';
      return;
    }

    this.reallocationError = '';
    this.reallocationMessage = '';
    this.roomReallocationService.createRequest(
      this.selectedReallocationRoomId,
      this.reallocationTargetRoomId,
      this.reallocationReason.trim()
    ).subscribe({
      next: () => {
        this.reallocationMessage = 'Request submitted. Occupants will not move until an Administrator approves it.';
        this.reallocationOptions = [];
        this.reallocationReason = '';
        this.loadReallocationRequests();
      },
      error: error => {
        this.reallocationError = error.error?.message
          ?? 'Unable to submit the room reallocation request.';
      }
    });
  }

  loadReallocationRequests(): void {
    this.reallocationError = '';
    this.roomReallocationService.getRequests().subscribe({
      next: requests => this.reallocationRequests = requests,
      error: error => {
        console.error('Room reallocation requests loading error:', error);
        this.reallocationError = error.error?.message
          ?? 'Unable to load room reallocation requests.';
      }
    });
  }

  reviewReallocation(request: RoomReallocation, approve: boolean): void {
    this.roomReallocationService.reviewRequest(
      request.roomReallocationRequestId,
      approve
    ).subscribe({
      next: response => {
        this.reallocationMessage = response.message;
        this.reallocationError = '';
        this.loadReallocationRequests();
        this.loadRooms();
      },
      error: error => {
        this.reallocationError = error.error?.message
          ?? 'Unable to review this room reallocation request.';
        this.loadReallocationRequests();
        this.loadRooms();
      }
    });
  }


  // =====================================================
  // EQUIPMENT MANAGEMENT
  // =====================================================

  equipment: Equipment[] = [];

  equipmentLoading = false;

  equipmentError = '';

  equipmentMessage = '';

  equipmentSearch = '';

  equipmentStatusFilter:
    'All' | 'ON' | 'OFF' | 'Faulty' = 'All';

  readonly equipmentCategories = [
    'Lighting',
    'Fans',
    'Air Conditioning',
    'Computers',
    'Projectors',
    'Laboratory Equipment',
    'Audio Visual',
    'Network Equipment',
    'Security Equipment',
    'Pumps',
    'Other'
  ];

  equipmentForm: EquipmentRequest = {
    equipmentName: '',
    equipmentType: 'Lighting',
    quantity: 1,
    powerRatingWatts: 40,
    isOperational: true,
    isSwitchedOn: false,
    roomId: 0
  };

  editingEquipmentId: number | null = null;

  private equipmentSubscription?: Subscription;


  get filteredEquipment(): Equipment[] {

    const query = this.equipmentSearch.trim().toLowerCase();

    return this.equipment.filter(item => {

      const matchesSearch =
        !query ||
        `${item.equipmentName}
          ${item.equipmentType ?? ''}
          ${this.getEquipmentRoomName(item.roomId)}`
          .toLowerCase()
          .includes(query);

      const matchesStatus =
        this.equipmentStatusFilter === 'All' ||
        (
          this.equipmentStatusFilter === 'ON' &&
          item.isSwitchedOn
        ) ||
        (
          this.equipmentStatusFilter === 'OFF' &&
          !item.isSwitchedOn &&
          item.isOperational
        ) ||
        (
          this.equipmentStatusFilter === 'Faulty' &&
          !item.isOperational
        );

      return matchesSearch && matchesStatus;

    });

  }


  loadEquipment(): void {

    this.equipmentSubscription?.unsubscribe();

    this.equipmentLoading = true;

    this.equipmentError = '';

    this.equipmentSubscription =
      this.equipmentService
        .getEquipment()
        .pipe(

          finalize(() => {

            this.equipmentLoading = false;

            this.cdr.detectChanges();

          })

        )
        .subscribe({

          next: (data: Equipment[]) => {

            this.equipment =
              Array.isArray(data) ? [...data] : [];

            this.generateEquipmentAlerts();
            this.cdr.detectChanges();

          },

          error: (error: HttpErrorResponse) => {

            console.error('Equipment API error:', error);

            this.equipmentError =
              'Unable to load equipment records.';

            this.cdr.detectChanges();

          }

        });

  }


  // =====================================================
  // EQUIPMENT STATISTICS
  // =====================================================

  getTotalEquipmentCount(): number {

    return this.equipment.length;

  }


  getActiveEquipmentCount(): number {

    return this.equipment.filter(
      item => item.isSwitchedOn && item.isOperational
    ).length;

  }


  getInactiveEquipmentCount(): number {

    return this.equipment.filter(
      item => !item.isSwitchedOn && item.isOperational
    ).length;

  }


  getNonOperationalEquipmentCount(): number {
    return this.equipment.filter(
      item => !item.isOperational
    ).length;
  }

  editEquipment(item: Equipment): void {
    if (!this.isAdministrator()) {
      this.equipmentError = 'Only an Administrator can edit equipment.';
      return;
    }

    if (item.hasActiveMaintenanceReport) {
      this.equipmentError =
        'Equipment under active maintenance cannot be edited or reassigned.';
      return;
    }

    this.equipmentError = '';
    this.equipmentMessage = '';
    this.editingEquipmentId = item.equipmentId;
    this.equipmentForm = {
      equipmentName: item.equipmentName,
      equipmentType: item.equipmentType,
      quantity: item.quantity,
      powerRatingWatts: item.powerRatingWatts,
      isOperational: item.isOperational,
      isSwitchedOn: item.isSwitchedOn,
      roomId: item.roomId
    };
  }

  cancelEquipmentEdit(): void {
    this.editingEquipmentId = null;
    this.resetEquipmentForm();
    this.equipmentError = '';
  }

  private resetEquipmentForm(): void {
    this.equipmentForm = {
      equipmentName: '',
      equipmentType: 'Lighting',
      quantity: 1,
      powerRatingWatts: 40,
      isOperational: true,
      isSwitchedOn: false,
      roomId: 0
    };
  }

  saveEquipment(): void {
    if (!this.isAdministrator()) {
      this.equipmentError = 'Only an Administrator can save equipment changes.';
      return;
    }

    const editingItem = this.equipment.find(
      item => item.equipmentId === this.editingEquipmentId
    );
    if (editingItem?.hasActiveMaintenanceReport) {
      this.equipmentError =
        'Equipment under active maintenance cannot be edited or reassigned.';
      return;
    }

    const request: EquipmentRequest = {
      ...this.equipmentForm,
      equipmentName: this.equipmentForm.equipmentName.trim(),
      quantity: Number(this.equipmentForm.quantity),
      powerRatingWatts: Number(this.equipmentForm.powerRatingWatts),
      roomId: Number(this.equipmentForm.roomId)
    };

    if (!request.equipmentName || !request.equipmentType ||
        !this.equipmentCategories.includes(request.equipmentType)) {
      this.equipmentError = 'Enter a name and select a supported category.';
      return;
    }

    if (!Number.isInteger(request.quantity) || request.quantity < 1 ||
        !Number.isFinite(request.powerRatingWatts) ||
        request.powerRatingWatts <= 0 ||
        !this.rooms.some(room => room.roomId === request.roomId)) {
      this.equipmentError = 'Enter a valid quantity, power rating and room.';
      return;
    }

    this.equipmentError = '';
    this.equipmentMessage = '';
    const saveOperation = this.editingEquipmentId === null
      ? this.equipmentService.addEquipment(request)
      : this.equipmentService.updateEquipment(
          this.editingEquipmentId,
          request
        );

    saveOperation.subscribe({
      next: () => {
        this.equipmentMessage = this.editingEquipmentId === null
          ? 'Equipment record added successfully.'
          : 'Equipment record updated successfully.';
        this.editingEquipmentId = null;
        this.resetEquipmentForm();
        this.loadEquipment();
      },
      error: (error: HttpErrorResponse) => {
        this.equipmentError = error.error?.message
          ?? 'Unable to save equipment changes to the database.';
        this.cdr.detectChanges();
      }
    });
  }


  // =====================================================
  // EQUIPMENT ROOM NAME
  // =====================================================

  getEquipmentRoomName(roomId: number): string {

    const room = this.rooms.find(
      item => Number(item.roomId) === Number(roomId)
    );

    return room?.roomName ?? `Room ${roomId}`;

  }


  // =====================================================
  // EQUIPMENT POWER LOAD
  // =====================================================

  getLightingLoad(): number {

    return this.equipment.reduce(
      (total, item) => {

        if (item.isSwitchedOn && item.isOperational) {

          return total +
            (
              Number(item.powerRatingWatts || 0) *
              Number(item.quantity || 1)
            );

        }

        return total;

      },
      0
    );

  }


  // =====================================================
  // EQUIPMENT STATUS UPDATE
  // =====================================================

  toggleEquipment(item: Equipment): void {

    if (!item.isOperational) {
      return;
    }

    this.equipmentService
      .toggleEquipment(item.equipmentId)
      .subscribe({

        next: () => {

          this.equipmentMessage =
            `${item.equipmentName} status updated successfully.`;

          this.loadEquipment();

        },

        error: (error: HttpErrorResponse) => {

          console.error('Equipment update error:', error);

          this.equipmentError =
            'Unable to update equipment status.';

          this.cdr.detectChanges();

        }

      });

  }


  // =====================================================
  // AUTOMATIC LIGHTING OPTIMIZATION
  // =====================================================

  optimizeLighting(): void {

    this.equipmentMessage = '';

    this.equipmentError = '';

    const eligibleEquipment = this.equipment.filter(item => {

      const room = this.rooms.find(
        currentRoom =>
          Number(currentRoom.roomId) === Number(item.roomId)
      );

      return (
        item.isOperational &&
        item.isSwitchedOn &&
        room &&
        !room.isOccupied &&
        `${item.equipmentType}`.toLowerCase().includes('light')
      );

    });

    if (eligibleEquipment.length === 0) {

      this.equipmentMessage =
        'No eligible lighting equipment found in available rooms.';

      return;

    }

    let completed = 0;

    let failed = 0;

    eligibleEquipment.forEach(item => {

      const updatedEquipment = {

        ...item,

        isSwitchedOn: false

      };

      this.equipmentService
        .updateEquipment(
          item.equipmentId,
          updatedEquipment
        )
        .subscribe({

          next: () => {

            completed++;

            if (
              completed + failed ===
              eligibleEquipment.length
            ) {

              this.equipmentMessage =
                `${completed} lighting devices switched OFF.`;

              this.loadEquipment();

            }

          },

          error: () => {

            failed++;

            if (
              completed + failed ===
              eligibleEquipment.length
            ) {

              this.equipmentMessage =
                `${completed} devices switched OFF. ${failed} updates failed.`;

              this.loadEquipment();

            }

          }
        });

    });

  }


  // =====================================================
  // ENERGY RECORDS
  // =====================================================

  energyRecords: EnergyRecord[] = [];

  energyRecordsLoading = false;

  energyRecordsError = '';

  selectedEnergyPeriod: string = 'Daily';

  peakUsage: number = 0;

  estimatedCost: number = 0;

  electricityRate: number = 7.5;

  energyData: number[] = [];

  energyLabels: string[] = [];

  private energySubscription?: Subscription;


  // =====================================================
  // ENERGY ENTRY FORM
  // =====================================================

  newEnergyRecord = {

    roomId: 0,

    energyConsumedKWh: 0,

    recordedAt: '',

    cost: 0

  };


  energySaving = false;

  energySaveMessage = '';

  energySaveError = '';


  // =====================================================
  // ENERGY KPI VALUES
  // =====================================================

  energyUsage: number = 0;
  energyRecommendationHours = 1;
  energyOptimizationSummary?: EnergyOptimizationSummary;
  energyOptimizationLoading = false;
  energyOptimizationError = '';
    // =====================================================
  // CALCULATE ENERGY COST
  // =====================================================

  calculateEnergyCost(): void {

    const units = Number(
      this.newEnergyRecord.energyConsumedKWh
    );

    this.newEnergyRecord.cost =
      units > 0
        ? Number((units * this.electricityRate).toFixed(2))
        : 0;

  }


  // =====================================================
  // SAVE ENERGY RECORD
  // =====================================================

  saveEnergyRecord(): void {

    this.energySaveMessage = '';

    this.energySaveError = '';

    const roomId = Number(this.newEnergyRecord.roomId);

    const units = Number(
      this.newEnergyRecord.energyConsumedKWh
    );

    if (
      !roomId ||
      !this.rooms.some(
        room => Number(room.roomId) === roomId
      )
    ) {

      this.energySaveError = 'Please select a valid room.';

      return;

    }

    if (!Number.isFinite(units) || units <= 0) {

      this.energySaveError =
        'Please enter a valid energy consumption value.';

      return;

    }

    if (!this.newEnergyRecord.recordedAt) {

      this.energySaveError =
        'Please select the reading date and time.';

      return;

    }

    const recordedDate = new Date(
      this.newEnergyRecord.recordedAt
    );

    if (Number.isNaN(recordedDate.getTime())) {

      this.energySaveError =
        'Please enter a valid date and time.';

      return;

    }

    this.calculateEnergyCost();

    const request = {

      roomId: roomId,

      energyConsumedKWh: units,

      recordedAt: recordedDate.toISOString(),

      cost: this.newEnergyRecord.cost

    };

    this.energySaving = true;

    this.energyRecordService
      .addEnergyRecord(request)
      .pipe(

        finalize(() => {

          this.energySaving = false;

          this.cdr.detectChanges();

        })

      )
      .subscribe({

        next: (savedRecord: any) => {

          this.energySaveMessage =
            'Energy reading saved successfully!';

          this.newEnergyRecord = {

            roomId: 0,

            energyConsumedKWh: 0,

            recordedAt: '',

            cost: 0

          };

          this.loadEnergyRecords();
          this.loadEnergyOptimization();

          if (savedRecord?.energyRecordId) {
            this.generateEnergyAlert({
              energyRecordId: Number(savedRecord.energyRecordId),
              roomId,
              energyConsumedKWh: units
            });
          }

        },

        error: (error: HttpErrorResponse) => {

          console.error('Energy record save error:', error);

          this.energySaveError =
            'Unable to save the energy reading. Check the backend API.';

        }

      });

  }


  // =====================================================
  // LOAD ENERGY RECORDS
  // =====================================================

  loadEnergyRecords(): void {

    this.energySubscription?.unsubscribe();

    this.energyRecordsLoading = true;

    this.energyRecordsError = '';

    this.energySubscription =
      this.energyRecordService
        .getEnergyRecords()
        .pipe(

          finalize(() => {

            this.energyRecordsLoading = false;

            this.changeEnergyPeriod();

            this.cdr.detectChanges();

          })

        )
        .subscribe({

          next: (data: EnergyRecord[]) => {

            this.energyRecords = Array.isArray(data)
              ? [...data].sort(
                  (a, b) =>
                    new Date(b.recordedAt).getTime() -
                    new Date(a.recordedAt).getTime()
                )
              : [];

            this.changeEnergyPeriod();
            this.updateAnalytics();

          },

          error: (error: HttpErrorResponse) => {

            console.error('Energy records loading error:', error);

            this.energyRecordsError =
              'Unable to load energy records.';

          }

        });

  }

  loadEnergyOptimization(): void {
    this.energyOptimizationError = '';

    const savedHours = Number(this.energyRecommendationHours);
    if (!Number.isFinite(savedHours) || savedHours <= 0 || savedHours > 24) {
      this.energyOptimizationSummary = undefined;
      this.energyOptimizationError =
        'Enter estimated switch-off hours greater than 0 and no more than 24.';
      return;
    }

    this.energyOptimizationSummary = undefined;
    this.energyOptimizationLoading = true;
    this.energyOptimizationService
      .getRecommendations(savedHours)
      .pipe(finalize(() => {
        this.energyOptimizationLoading = false;
        this.cdr.detectChanges();
      }))
      .subscribe({
        next: summary => {
          this.energyOptimizationSummary = summary;
          this.electricityRate = summary.electricityRatePerKWh;
        },
        error: (error: HttpErrorResponse) => {
          console.error('Energy optimization loading error:', error);
          this.energyOptimizationError = error.error?.message
            ?? 'Unable to calculate potential savings. Check the equipment records and API connection.';
        }
      });
  }


  // =====================================================
  // FILTER ENERGY RECORDS
  // =====================================================

  getFilteredEnergyRecords(): EnergyRecord[] {
  const now = new Date();
  const start = new Date(now);

  if (this.selectedEnergyPeriod === 'Daily') {
    start.setHours(0, 0, 0, 0);
  }
  else if (this.selectedEnergyPeriod === 'Weekly') {
    start.setDate(now.getDate() - 6);
    start.setHours(0, 0, 0, 0);
  }
  else {
    start.setDate(now.getDate() - 29);
    start.setHours(0, 0, 0, 0);
  }

  return this.energyRecords.filter(record => {
    const date = new Date(record.recordedAt);
    return date >= start && date <= now;
  });
}

  // =====================================================
  // CHANGE REPORTING PERIOD
  // =====================================================

  changeEnergyPeriod(): void {

    const records = this.getFilteredEnergyRecords();

    this.energyUsage = records.reduce(
      (total, record) =>
        total + Number(record.energyConsumedKWh || 0),
      0
    );

    this.estimatedCost = records.reduce(
      (total, record) =>
        total + Number(record.cost || 0),
      0
    );

    this.peakUsage = records.length > 0
      ? Math.max(
          ...records.map(record =>
            Number(record.energyConsumedKWh || 0)
          )
        )
      : 0;

    this.updateEnergyChart();

  }


  // =====================================================
  // UPDATE ENERGY CHART DATA
  // =====================================================

updateEnergyChart(): void {
  const records = this.getFilteredEnergyRecords();

  this.energyData = records.map(record =>
    Number(record.energyConsumedKWh || 0)
  );

  this.energyLabels = records.map(record =>
    new Date(record.recordedAt).toLocaleDateString()
  );

  this.cdr.detectChanges();

  if (this.chart) {
    this.chart.data.labels = this.energyLabels;
    this.chart.data.datasets[0].data = this.energyData;
    this.chart.update();
  }
  else if (this.selectedSection === 'energy') {
    setTimeout(() => this.createEnergyChart(), 150);
  }
}


  // =====================================================
// CHART CONFIGURATION
// =====================================================

@ViewChild('energyChart')
energyChart?: ElementRef<HTMLCanvasElement>;

chart: Chart | undefined;


ngAfterViewInit(): void {
  if (this.selectedSection === 'energy') {
    setTimeout(() => this.createEnergyChart(), 150);
  }
}


createEnergyChart(): void {
  const canvas = this.energyChart?.nativeElement;

  if (!canvas) {
    return;
  }

  if (this.chart) {
    this.chart.destroy();
    this.chart = undefined;
  }

  this.chart = new Chart(canvas, {
    type: 'line',

    data: {
      labels: this.energyLabels,

      datasets: [{
        label: 'Energy Consumption (kWh)',
        data: this.energyData,
        borderWidth: 3,
        tension: 0.4,
        fill: true
      }]
    },

    options: {
      responsive: true,
      maintainAspectRatio: false,

      plugins: {
        legend: {
          display: true
        }
      },

      scales: {
        y: {
          beginAtZero: true,

          title: {
            display: true,
            text: 'Energy (kWh)'
          }
        },

        x: {
          title: {
            display: true,
            text: 'Date'
          }
        }
      }
    }
  });
}
  // =====================================================
  // ANALYTICS MODULE
  // =====================================================

  selectedAnalyticsPeriod = 'Weekly';

  analyticsTotalEnergy = 0;
  analyticsCost = 0;
  analyticsPeakUsage = 0;
  analyticsChartData: Array<{ label: string; value: number }> = [];
  analyticsPeriod: string[] = ['Daily', 'Weekly', 'Monthly', 'Yearly'];

  get roomAnalytics(): Array<{ name: string; energy: number; cost: number }> {
    const totals = new Map<number, { name: string; energy: number; cost: number }>();
    for (const record of this.energyRecords) {
      const current = totals.get(record.roomId) ?? {
        name: record.roomName || `Room ${record.roomId}`,
        energy: 0,
        cost: 0
      };
      current.energy += Number(record.energyConsumedKWh || 0);
      current.cost += Number(record.cost || 0);
      totals.set(record.roomId, current);
    }
    return Array.from(totals.values());
  }


  updateAnalytics(): void {
    const now = new Date();
    const start = new Date(now);
    if (this.selectedAnalyticsPeriod === 'Daily') {
      start.setHours(0, 0, 0, 0);
    } else if (this.selectedAnalyticsPeriod === 'Weekly') {
      start.setDate(now.getDate() - 6);
      start.setHours(0, 0, 0, 0);
    } else if (this.selectedAnalyticsPeriod === 'Monthly') {
      start.setDate(now.getDate() - 29);
      start.setHours(0, 0, 0, 0);
    } else {
      start.setFullYear(now.getFullYear() - 1);
    }

    const records = this.energyRecords.filter(record => {
      const date = new Date(record.recordedAt);
      return date >= start && date <= now;
    });
    this.analyticsTotalEnergy = records.reduce(
      (total, record) => total + Number(record.energyConsumedKWh || 0),
      0
    );
    this.analyticsCost = records.reduce(
      (total, record) => total + Number(record.cost || 0),
      0
    );
    this.analyticsPeakUsage = records.reduce(
      (peak, record) => Math.max(peak, Number(record.energyConsumedKWh || 0)),
      0
    );

    const grouped = new Map<string, number>();
    for (const record of records) {
      const date = new Date(record.recordedAt);
      const label = this.selectedAnalyticsPeriod === 'Daily'
        ? date.toLocaleTimeString([], { hour: 'numeric' })
        : this.selectedAnalyticsPeriod === 'Yearly'
          ? date.toLocaleDateString([], { month: 'short', year: 'numeric' })
          : date.toLocaleDateString();
      grouped.set(
        label,
        (grouped.get(label) ?? 0) + Number(record.energyConsumedKWh || 0)
      );
    }
    this.analyticsChartData = Array.from(grouped, ([label, value]) => ({
      label,
      value
    }));
  }


  // =====================================================
  // EXPORT ANALYTICS CSV REPORT
  // =====================================================

  exportAnalyticsCSV(): void {

    const headers = [
      'Room',
      'Energy Usage (kWh)',
      'Energy Cost'
    ];

    const rows = this.roomAnalytics.map(
      item => [
        item.name,
        item.energy.toFixed(3),
        item.cost.toFixed(2)
      ]
    );

    const csvContent = [
      headers.join(','),
      ...rows.map(
        row =>
          row.map(
            value => `"${value.replace(/"/g, '""')}"`
          ).join(',')
      )
    ].join('\n');

    const blob = new Blob(
      [csvContent],
      { type: 'text/csv;charset=utf-8;' }
    );

    const url = URL.createObjectURL(blob);

    const link = document.createElement('a');

    link.href = url;

    link.download = 'EcoNexus_Analytics_Report.csv';

    document.body.appendChild(link);

    link.click();

    document.body.removeChild(link);

    URL.revokeObjectURL(url);

  }


  // =====================================================
  // ALERTS AND MAINTENANCE
  // =====================================================

  maintenanceReports: MaintenanceReport[] = [];
  maintenanceLoading = false;
  maintenanceSaving = false;
  maintenanceError = '';
  maintenanceDateServerError = '';
  maintenanceMessage = '';
  maintenanceBusyReportId: number | null = null;
  maintenanceForm: CreateMaintenanceReport = {
    equipmentId: 0,
    description: '',
    expectedRepairDurationHours: 24,
    expectedCompletionDate: ''
  };

  loadMaintenanceReports(): void {
    this.maintenanceLoading = true;
    this.maintenanceError = '';

    this.maintenanceService
      .getReports()
      .pipe(finalize(() => {
        this.maintenanceLoading = false;
        this.cdr.detectChanges();
      }))
      .subscribe({
        next: reports => {
          this.maintenanceReports = Array.isArray(reports) ? reports : [];
        },
        error: (error: HttpErrorResponse) => {
          console.error('Maintenance reports loading error:', error);
          this.maintenanceError =
            'Unable to load maintenance reports.';
        }
      });
  }

  submitMaintenanceReport(): void {
    this.maintenanceError = '';
    this.maintenanceDateServerError = '';
    this.maintenanceMessage = '';

    const equipment = this.equipment.find(
      item => item.equipmentId === Number(this.maintenanceForm.equipmentId)
    );
    const expectedCompletionDate =
      this.maintenanceForm.expectedCompletionDate;
    const duration = Number(
      this.maintenanceForm.expectedRepairDurationHours
    );
    if (!equipment) {
      this.maintenanceError = 'Select a valid equipment record.';
      return;
    }
    if (!this.maintenanceForm.description.trim()) {
      this.maintenanceError = 'Enter a description of the damage.';
      return;
    }
    if (!Number.isFinite(duration) || duration < 0.25 || duration > 10000) {
      this.maintenanceError = 'Expected repair duration must be at least 0.25 hours.';
      return;
    }
    if (
      !this.isMaintenanceDateAllowed(expectedCompletionDate)
    ) {
      this.maintenanceDateServerError =
        'Expected completion date must be today or a future date.';
      return;
    }

    this.maintenanceSaving = true;
    this.maintenanceService.createReport({
      equipmentId: equipment.equipmentId,
      description: this.maintenanceForm.description.trim(),
      expectedRepairDurationHours: duration,
      expectedCompletionDate
    }).pipe(finalize(() => {
      this.maintenanceSaving = false;
      this.cdr.detectChanges();
    })).subscribe({
      next: () => {
        this.maintenanceMessage =
          'Maintenance report submitted. The equipment is unavailable until repair completion.';
        this.maintenanceForm = {
          equipmentId: 0,
          description: '',
          expectedRepairDurationHours: 24,
          expectedCompletionDate: ''
        };
        this.loadEquipment();
        this.loadMaintenanceReports();
      },
      error: (error: HttpErrorResponse) => {
        console.error('Maintenance report submission error:', error);
        const apiFieldErrors = error.error?.errors as
          | Record<string, string[]>
          | undefined;
        const completionDateError = apiFieldErrors?.['ExpectedCompletionDate']
          ?? apiFieldErrors?.['expectedCompletionDate'];
        if (completionDateError?.length) {
          this.maintenanceDateServerError = completionDateError[0];
        } else {
          this.maintenanceError = error.error?.message
            ?? 'Unable to submit the maintenance report.';
        }
        this.loadMaintenanceReports();
        this.loadEquipment();
      }
    });
  }

  updateMaintenanceStatus(
    report: MaintenanceReport,
    status: MaintenanceStatus
  ): void {
    this.maintenanceError = '';
    this.maintenanceMessage = '';
    this.maintenanceBusyReportId = report.maintenanceReportId;

    this.maintenanceService
      .updateStatus(report.maintenanceReportId, status)
      .pipe(finalize(() => {
        this.maintenanceBusyReportId = null;
        this.cdr.detectChanges();
      }))
      .subscribe({
        next: () => {
          this.maintenanceMessage =
            `Maintenance report #${report.maintenanceReportId} updated to ${status}.`;
          this.loadMaintenanceReports();
          if (status === 'Completed') {
            this.loadEquipment();
          }
        },
        error: (error: HttpErrorResponse) => {
          console.error('Maintenance status update error:', error);
          this.maintenanceError = error.error?.message
            ?? 'Unable to update maintenance status.';
          this.loadMaintenanceReports();
          this.loadEquipment();
        }
      });
  }

  getMaintenanceCount(status: MaintenanceStatus): number {
    return this.maintenanceReports.filter(
      report => report.status === status
    ).length;
  }


  alerts: Alert[] = [];

  alertSearch = '';

  alertStatusFilter:
    'All' | 'Open' | 'Acknowledged' | 'Resolved' = 'All';

  alertSeverityFilter:
    'All' | 'Critical' | 'Warning' | 'Information' = 'All';

  alertsLoading = false;
  alertError = '';

  get filteredAlerts(): Alert[] {
    const query = this.alertSearch.trim().toLowerCase();

    return this.alerts.filter(alert => {
      const matchesText =
        !query ||
        `${alert.title} ${alert.description} ${alert.category}`
          .toLowerCase()
          .includes(query);

      const matchesStatus =
        this.alertStatusFilter === 'All' ||
        alert.status === this.alertStatusFilter;

      const matchesSeverity =
        this.alertSeverityFilter === 'All' ||
        alert.severity === this.alertSeverityFilter;

      return matchesText && matchesStatus && matchesSeverity;
    });
  }

  // Retrieve persistent alerts from the backend database.
  loadAlerts(): void {
    this.alertsLoading = true;
    this.alertError = '';

    this.alertService.getAlerts()
      .pipe(finalize(() => {
        this.alertsLoading = false;
        this.cdr.detectChanges();
      }))
      .subscribe({
        next: (data: Alert[]) => {
          this.alerts = Array.isArray(data) ? data : [];
        },
        error: (error: HttpErrorResponse) => {
          console.error('Alert loading error:', error);
          this.alertError = 'Unable to load alerts. Check the backend API.';
        }
      });
  }

  // Create one persistent Critical alert for each faulty equipment item.
  // Existing alerts are checked first to avoid duplicates, including resolved ones.
  generateEquipmentAlerts(): void {
    const faultyEquipment = this.equipment.filter(
      item => !item.isOperational
    );

    if (faultyEquipment.length === 0) {
      return;
    }

    this.alertService.getAlerts().subscribe({
      next: existingAlerts => {
        const currentAlerts = Array.isArray(existingAlerts)
          ? existingAlerts
          : [];

        const missingEquipment = faultyEquipment.filter(item =>
          !currentAlerts.some(alert =>
            alert.sourceType === 'Equipment' &&
            Number(alert.sourceId) === Number(item.equipmentId)
          )
        );

        missingEquipment.forEach(item => {
          this.alertService.createAlert({
            title: item.equipmentName,
            description:
              `Equipment in ${this.getEquipmentRoomName(item.roomId)} requires inspection or maintenance.`,
            severity: 'Critical',
            category: 'Equipment',
            sourceType: 'Equipment',
            sourceId: item.equipmentId
          }).subscribe({
            next: () => this.loadAlerts(),
            error: error => console.error('Equipment alert creation error:', error)
          });
        });
      },
      error: error => console.error('Unable to check existing equipment alerts:', error)
    });
  }

  // Create a persistent Warning alert when a saved reading exceeds the configured threshold.
  // The source record is checked first so the same reading cannot create duplicate alerts.
  generateEnergyAlert(record: {
    energyRecordId: number;
    roomId: number;
    energyConsumedKWh: number;
  }): void {
    const threshold = Number(this.energyThreshold);
    const reading = Number(record.energyConsumedKWh);

    if (!this.energyAlerts ||
        !Number.isFinite(threshold) || threshold <= 0 ||
        !Number.isFinite(reading) || reading <= threshold ||
        !record.energyRecordId) {
      return;
    }

    this.alertService.getAlerts().subscribe({
      next: existingAlerts => {
        const alreadyCreated = (Array.isArray(existingAlerts) ? existingAlerts : [])
          .some(alert =>
            alert.sourceType === 'EnergyRecord' &&
            Number(alert.sourceId) === Number(record.energyRecordId)
          );

        if (alreadyCreated) {
          this.loadAlerts();
          return;
        }

        const roomName = this.getEquipmentRoomName(record.roomId);

        this.alertService.createAlert({
          title: 'High Energy Consumption',
          description:
            `${reading} kWh recorded in ${roomName}. Configured threshold: ${threshold} kWh.`,
          severity: 'Warning',
          category: 'Energy',
          sourceType: 'EnergyRecord',
          sourceId: record.energyRecordId
        }).subscribe({
          next: () => this.loadAlerts(),
          error: error => {
            console.error('Energy alert creation error:', error);
            this.alertError = 'The energy reading was saved, but its alert could not be created.';
            this.cdr.detectChanges();
          }
        });
      },
      error: error => {
        console.error('Unable to check existing energy alerts:', error);
        this.alertError = 'Unable to verify whether an energy alert already exists.';
        this.cdr.detectChanges();
      }
    });
  }

  acknowledgeAlert(id: number): void {
    this.alertError = '';

    this.alertService.acknowledgeAlert(id).subscribe({
      next: () => this.loadAlerts(),
      error: error => {
        console.error('Acknowledge alert error:', error);
        this.alertError = 'Unable to acknowledge this alert.';
      }
    });
  }

  resolveAlert(id: number): void {
    this.alertError = '';

    this.alertService.resolveAlert(id).subscribe({
      next: () => this.loadAlerts(),
      error: error => {
        console.error('Resolve alert error:', error);
        this.alertError = 'Unable to resolve this alert.';
      }
    });
  }

  getOpenAlertCount(): number {
    return this.alerts.filter(item => item.status === 'Open').length;
  }

  getCriticalAlertCount(): number {
    return this.alerts.filter(
      item => item.severity === 'Critical' && item.status !== 'Resolved'
    ).length;
  }

  getResolvedAlertCount(): number {
    return this.alerts.filter(item => item.status === 'Resolved').length;
  }


  // =====================================================
  // SETTINGS
  // =====================================================

  energyOptimization = true;

  automaticLighting = true;

  energyAlerts = true;

  roomMonitoring = false;

  energyThreshold = 400;

  alertEmail = '';

  settingsMessage = '';

  settingsError = '';


  loadSettings(): void {

    try {

      const saved =
        localStorage.getItem('econexus-settings');

      if (!saved) {
        return;
      }

      const settings = JSON.parse(saved);

      this.energyOptimization =
        settings.energyOptimization ?? true;

      this.automaticLighting =
        settings.automaticLighting ?? true;

      this.energyAlerts =
        settings.energyAlerts ?? true;

      this.roomMonitoring =
        settings.roomMonitoring ?? false;

      this.energyThreshold =
        settings.energyThreshold ?? 400;

      this.alertEmail =
        settings.alertEmail ?? '';

    }

    catch (error) {

      console.error(
        'Unable to load saved settings:',
        error
      );

    }

  }


  saveSettings(): void {
    if (!this.isAdministrator()) { this.settingsError = 'Access denied. Only an Administrator can change system settings.'; return; }

    this.settingsError = '';

    this.settingsMessage = '';

    if (
      !Number.isFinite(Number(this.energyThreshold)) ||
      Number(this.energyThreshold) <= 0
    ) {

      this.settingsError =
        'Enter a valid energy threshold greater than zero.';

      return;

    }

    this.energyThreshold = Number(this.energyThreshold);

    const settings = {

      energyOptimization: this.energyOptimization,

      automaticLighting: this.automaticLighting,

      energyAlerts: this.energyAlerts,

      roomMonitoring: this.roomMonitoring,

      energyThreshold: Number(this.energyThreshold),

      alertEmail: this.alertEmail

    };

    try {

      localStorage.setItem(
        'econexus-settings',
        JSON.stringify(settings)
      );

      this.settingsMessage =
        'Settings saved successfully.';

    }

    catch (error) {

      console.error('Settings save error:', error);

      this.settingsError =
        'Unable to save settings in this browser.';

    }

  }


  resetSettings(): void {
    if (!this.isAdministrator()) { this.settingsError = 'Access denied. Only an Administrator can reset system settings.'; return; }

    this.energyOptimization = true;

    this.automaticLighting = true;

    this.energyAlerts = true;

    this.roomMonitoring = false;

    this.energyThreshold = 400;

    this.alertEmail = '';

    this.saveSettings();

  }


  // =====================================================
  // INITIALIZATION
  // =====================================================

  ngOnInit(): void {

    console.log(
      'EcoNexus Campus Resource Management initialized.'
    );

    this.loadSettings();
  }


  // =====================================================
  // CLEANUP
  // =====================================================

  ngOnDestroy(): void {

    this.departmentSubscription?.unsubscribe();

    this.roomSubscription?.unsubscribe();

    this.equipmentSubscription?.unsubscribe();

    this.energySubscription?.unsubscribe();

    this.chart?.destroy();

  }

}
