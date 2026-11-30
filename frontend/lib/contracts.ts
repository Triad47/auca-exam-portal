export type Session = { id: string; fullName: string; email: string; roles: string[]; mustChangePassword: boolean; twoFactorSetupRequired: boolean };
export type Branding = {
  institutionName: string;
  shortName: string;
  logoUrl: string;
};
export type Presentation = {
  academicYear: string;
  semester: number;
  announcementEnabled: boolean;
  announcement: string | null;
};
export type Course = { id: number; code: string; title: string; credits: number; departmentName: string };
export type Department = { id: number; name: string; facultyName: string };
export type PagedList<T> = {
  items: T[]; page: number; pageSize: number; totalCount: number; totalPages: number; hasPrevious: boolean; hasNext: boolean;
};
