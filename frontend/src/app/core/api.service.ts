import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { API_BASE_URL } from './config';

export interface Product {
  id: number;
  name: string;
  genericName: string | null;
  form: string;
  strength: string | null;
  unitPrice: number;
  reorderLevel: number;
  stockOnHand: number;
  nearestExpiry: string | null;
}

export interface LowStockItem {
  id: number;
  name: string;
  reorderLevel: number;
  stockOnHand: number;
}

export interface ExpiringBatch {
  id: number;
  productName: string;
  batchNumber: string;
  expiryDate: string;
  quantityOnHand: number;
  daysLeft: number;
}

export interface AlertsResponse {
  lowStock: LowStockItem[];
  expiringSoon: ExpiringBatch[];
}

export interface DispenseResult {
  productId: number;
  quantity: number;
  lines: { batchNumber: string; expiryDate: string; quantity: number }[];
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  constructor(private readonly http: HttpClient) {}

  getProducts(search = '') {
    let params = new HttpParams();
    if (search) {
      params = params.set('search', search);
    }
    return this.http.get<Product[]>(`${API_BASE_URL}/products`, { params });
  }

  getAlerts() {
    return this.http.get<AlertsResponse>(`${API_BASE_URL}/alerts`);
  }

  dispense(productId: number, quantity: number, reference: string) {
    return this.http.post<DispenseResult>(`${API_BASE_URL}/dispense`, { productId, quantity, reference });
  }

  receiveStock(productId: number, batchNumber: string, expiryDate: string, quantity: number) {
    return this.http.post(`${API_BASE_URL}/batches`, { productId, batchNumber, expiryDate, quantity });
  }
}
