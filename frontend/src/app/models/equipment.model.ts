export type EquipmentStatus = 'Available' | 'Assigned' | 'Maintenance' | 'Retired';

export interface Equipment {
  id: string;
  assetTag: string;
  name: string;
  category: string;
  status: EquipmentStatus;
  assignedTo: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface EquipmentPayload {
  assetTag: string;
  name: string;
  category: string;
  status: EquipmentStatus;
  assignedTo: string | null;
}
