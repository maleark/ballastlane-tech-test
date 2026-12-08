export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  username: string;
  email: string;
  password: string;
}

export interface AuthResponse {
  token: string;
  username: string;
  email: string;
  role: string;
}

export interface StatusResponse {
  service: string;
  access: string;
  message?: string;
  username?: string;
  email?: string;
  role?: string;
  timestamp: string;
}
