import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, ValidatorFn } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { EquipmentService } from '../../services/equipment.service';
import { Equipment, EquipmentPayload, EquipmentStatus } from '../../models/equipment.model';

const requiredTrimmed: ValidatorFn = (control) =>
  typeof control.value === 'string' && control.value.trim().length > 0
    ? null
    : { required: true };

@Component({
  selector: 'app-inventory',
  imports: [ReactiveFormsModule],
  templateUrl: './inventory.html',
  styleUrl: './inventory.css',
})
export class Inventory implements OnInit {
  readonly authService = inject(AuthService);
  private readonly equipmentService = inject(EquipmentService);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);

  readonly statuses: EquipmentStatus[] = ['Available', 'Assigned', 'Maintenance', 'Retired'];

  readonly items = signal<Equipment[]>([]);
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly editingId = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);
  readonly feedbackMessage = signal<string | null>(null);
  readonly searchTerm = signal('');
  readonly statusFilter = signal('ALL');

  readonly filteredItems = computed(() => {
    const query = this.searchTerm().trim().toLowerCase();
    const status = this.statusFilter();

    return this.items().filter((item) => {
      const matchesStatus = status === 'ALL' || item.status === status;
      const matchesQuery =
        !query ||
        item.assetTag.toLowerCase().includes(query) ||
        item.name.toLowerCase().includes(query) ||
        item.category.toLowerCase().includes(query) ||
        (item.assignedTo?.toLowerCase().includes(query) ?? false);
      return matchesStatus && matchesQuery;
    });
  });

  readonly form = this.fb.nonNullable.group(
    {
      assetTag: ['', requiredTrimmed],
      name: ['', requiredTrimmed],
      category: ['', requiredTrimmed],
      status: ['Available' as EquipmentStatus, requiredTrimmed],
      assignedTo: [''],
    },
    {
      validators: (form) => {
        const assignedTo = (form.get('assignedTo')?.value as string | undefined) ?? '';
        return form.get('status')?.value === 'Assigned' && assignedTo.trim().length === 0
          ? { assignedToRequired: true }
          : null;
      },
    },
  );

  ngOnInit(): void {
    this.loadItems();
  }

  loadItems(): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    this.equipmentService.getAll().subscribe({
      next: (data) => {
        this.items.set(data);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(err?.error?.error ?? 'Failed to load equipment inventory.');
      },
    });
  }

  onSubmit(): void {
    this.errorMessage.set(null);
    this.feedbackMessage.set(null);

    if (this.form.hasError('assignedToRequired')) {
      this.errorMessage.set("Assigned To is required when status is 'Assigned'.");
      return;
    }

    if (this.form.invalid) {
      this.errorMessage.set('Asset Tag, Name, Category, and Status are required.');
      return;
    }

    const raw = this.form.getRawValue();
    const payload: EquipmentPayload = {
      assetTag: raw.assetTag.trim(),
      name: raw.name.trim(),
      category: raw.category.trim(),
      status: raw.status,
      assignedTo: raw.assignedTo.trim() || null,
    };

    this.saving.set(true);
    const id = this.editingId();
    const request$ = id
      ? this.equipmentService.update(id, payload)
      : this.equipmentService.create(payload);

    request$.subscribe({
      next: () => {
        this.saving.set(false);
        this.feedbackMessage.set(id ? 'Equipment updated.' : 'Equipment created.');
        this.cancelEdit();
        this.loadItems();
      },
      error: (err) => {
        this.saving.set(false);
        this.errorMessage.set(err?.error?.error ?? 'Could not save equipment.');
      },
    });
  }

  startEdit(item: Equipment): void {
    this.editingId.set(item.id);
    this.errorMessage.set(null);
    this.feedbackMessage.set(null);
    this.form.patchValue({
      assetTag: item.assetTag,
      name: item.name,
      category: item.category,
      status: item.status,
      assignedTo: item.assignedTo ?? '',
    });
  }

  cancelEdit(): void {
    this.editingId.set(null);
    this.form.reset({
      assetTag: '',
      name: '',
      category: '',
      status: 'Available',
      assignedTo: '',
    });
  }

  deleteItem(item: Equipment): void {
    if (!confirm(`Delete ${item.assetTag} (${item.name})?`)) return;

    this.errorMessage.set(null);
    this.feedbackMessage.set(null);
    this.equipmentService.delete(item.id).subscribe({
      next: () => {
        this.feedbackMessage.set(`Deleted ${item.assetTag}.`);
        if (this.editingId() === item.id) {
          this.cancelEdit();
        }
        this.loadItems();
      },
      error: (err) => {
        this.errorMessage.set(err?.error?.error ?? 'Could not delete equipment.');
      },
    });
  }

  testProtectedEndpoint(): void {
    this.errorMessage.set(null);
    this.authService.getProtectedStatus().subscribe({
      next: (res) =>
        this.feedbackMessage.set(
          `${res.access} — Verified JWT for ${res.username} (${res.role}) via ${res.service}.`
        ),
      error: () => this.errorMessage.set('Authorized endpoint check failed.'),
    });
  }

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/login']);
  }
}
