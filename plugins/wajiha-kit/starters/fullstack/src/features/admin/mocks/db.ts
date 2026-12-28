import type { Me, Supplier, User } from '../types/api';
import { seedMe, seedSuppliers, seedUsers } from './seed';

/** The mock API's memory. resetMockDb() puts the demo data back (tests call it between cases). */
export const db: { suppliers: Supplier[]; users: User[]; me: Me; nextId: number } = {
  suppliers: seedSuppliers(),
  users: seedUsers(),
  me: seedMe('Demo Admin'),
  nextId: 1000,
};

export function resetMockDb(): void {
  db.suppliers = seedSuppliers();
  db.users = seedUsers();
  db.me = seedMe('Demo Admin');
  db.nextId = 1000;
}
