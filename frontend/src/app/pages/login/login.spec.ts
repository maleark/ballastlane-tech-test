import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { authInterceptor } from '../../interceptors/auth.interceptor';
import { API_URLS } from '../../services/api.config';
import { AuthService } from '../../services/auth.service';
import { Login } from './login';

describe('Login', () => {
  let component: Login;
  let fixture: ComponentFixture<Login>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    localStorage.clear();

    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Login);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should log in with demo credentials and navigate to inventory', () => {
    const router = TestBed.inject(Router);
    const navigate = spyOn(router, 'navigate').and.resolveTo(true);
    component.fillDemo();

    component.onSubmit();

    const request = httpMock.expectOne(`${API_URLS.auth}/auth/login`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      email: 'admin@demo.com',
      password: 'Demo123!',
    });
    request.flush({
      token: 'demo-token',
      username: 'admin',
      email: 'admin@demo.com',
      role: 'Admin',
    });

    expect(TestBed.inject(AuthService).isAuthenticated()).toBeTrue();
    expect(component.loading()).toBeFalse();
    expect(navigate).toHaveBeenCalledWith(['/inventory']);
  });
});
