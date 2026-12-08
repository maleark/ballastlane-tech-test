import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { authInterceptor } from '../../interceptors/auth.interceptor';
import { Equipment } from '../../models/equipment.model';
import { API_URLS } from '../../services/api.config';
import { Inventory } from './inventory';

describe('Inventory', () => {
  const equipmentUrl = `${API_URLS.inventory}/equipment`;
  let component: Inventory;
  let fixture: ComponentFixture<Inventory>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    localStorage.clear();

    await TestBed.configureTestingModule({
      imports: [Inventory],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Inventory);
    component = fixture.componentInstance;
    fixture.detectChanges();
    httpMock.expectOne(equipmentUrl).flush([]);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('should create and load equipment', () => {
    expect(component).toBeTruthy();
    expect(component.items()).toEqual([]);
    expect(component.loading()).toBeFalse();
  });

  it('should reject whitespace-only required fields before submitting', () => {
    component.form.patchValue({
      assetTag: '   ',
      name: '   ',
      category: '   ',
      status: 'Available',
    });

    component.onSubmit();

    expect(component.form.invalid).toBeTrue();
    expect(component.errorMessage()).toBe('Asset Tag, Name, Category, and Status are required.');
    httpMock.expectNone(equipmentUrl);
  });

  it('should require an assignee for assigned equipment', () => {
    component.form.patchValue({
      assetTag: 'LT-1005',
      name: 'MacBook Air M3',
      category: 'Laptop',
      status: 'Assigned',
      assignedTo: '   ',
    });

    component.onSubmit();

    expect(component.form.hasError('assignedToRequired')).toBeTrue();
    expect(component.errorMessage()).toBe("Assigned To is required when status is 'Assigned'.");
    httpMock.expectNone(equipmentUrl);
  });

  it('should submit assigned equipment with a nonblank assignee', () => {
    const equipment: Equipment = {
      id: '1',
      assetTag: 'LT-1005',
      name: 'MacBook Air M3',
      category: 'Laptop',
      status: 'Assigned',
      assignedTo: 'Martin',
      createdAt: '2026-12-08T00:00:00Z',
      updatedAt: '2026-12-08T00:00:00Z',
    };
    component.form.patchValue({
      assetTag: equipment.assetTag,
      name: equipment.name,
      category: equipment.category,
      status: equipment.status,
      assignedTo: ' Martin ',
    });

    component.onSubmit();

    const createRequest = httpMock.expectOne(equipmentUrl);
    expect(createRequest.request.method).toBe('POST');
    expect(createRequest.request.body.assignedTo).toBe('Martin');
    createRequest.flush(equipment);
    httpMock.expectOne(equipmentUrl).flush([equipment]);

    expect(component.feedbackMessage()).toBe('Equipment created.');
    expect(component.items()).toEqual([equipment]);
    expect(component.saving()).toBeFalse();
  });
});
