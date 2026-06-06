export interface ManagerDashboard {
  totalTeacherCount: number;
  totalStudentCount: number;
  totalCourseCount: number;
  totalExamCount: number;
}

export interface ManagerUser {
  id: string;
  fullName: string;
  email: string;
  role: string;
  roleDisplayName: string;
  isActive: boolean;
  createdAt: string;
}

export interface CreateManagerUserRequest {
  fullName: string;
  email: string;
  password: string;
}

export interface Course {
  id: string;
  name: string;
  code: string;
  description: string;
  isActive: boolean;
  createdAt: string;
}

export interface CreateCourseRequest {
  name: string;
  code: string;
  description: string;
}

export interface CourseAssignmentUser {
  id: string;
  fullName: string;
  email: string;
  role: string;
  roleDisplayName: string;
  isActive: boolean;
  assignedAt: string;
}

export interface AssignUserToCourseRequest {
  userId: string;
}

export interface ManagerResult {
  studentExamId: string;
  examId: string;
  examTitle: string;
  courseName: string;
  teacherFullName: string;
  studentFullName: string;
  studentEmail: string;
  totalQuestionCount: number;
  correctCount: number;
  wrongCount: number;
  blankCount: number;
  score: number;
  submittedAt: string;
}

export interface ManagerResultDetail extends Omit<ManagerResult, 'examId'> {
  questions: ManagerResultQuestion[];
}

export interface ManagerResultQuestion {
  questionText: string;
  selectedOptionText: string | null;
  correctOptionText: string;
  isCorrect: boolean;
  isBlank: boolean;
}
