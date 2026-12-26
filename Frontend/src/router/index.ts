import type { RouteRecordRaw } from 'vue-router'
import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { decideNavigation, HOME_PATH } from './guards'

const documentView = () => import('@/views/documents/DocumentView.vue')

const routes: RouteRecordRaw[] = [
  {
    path: '/login',
    name: 'login',
    component: () => import('@/views/auth/LoginView.vue'),
    meta: { title: 'Sign in', guestOnly: true },
  },
  {
    path: '/register',
    name: 'register',
    component: () => import('@/views/auth/RegisterView.vue'),
    meta: { title: 'Create account', guestOnly: true },
  },
  { path: '/', redirect: HOME_PATH },
  {
    path: '/documents',
    component: () => import('@/layouts/AppLayout.vue'),
    meta: { requiresAuth: true, section: 'Documents' },
    children: [
      { path: '', name: 'my-documents', component: () => import('@/views/documents/MyDocumentsView.vue'), meta: { title: 'My documents' } },
      { path: 'shared', name: 'shared-documents', component: () => import('@/views/documents/SharedDocumentsView.vue'), meta: { title: 'Shared with me' } },
    ],
  },
  // The editor uses the whole window, so it sits outside AppLayout. A new document is only stored on its first save.
  { path: '/documents/new', name: 'new-document', component: documentView, meta: { title: 'New document', requiresAuth: true } },
  { path: '/documents/:id', name: 'document', component: documentView, meta: { title: 'Document', requiresAuth: true } },
  {
    path: '/:pathMatch(.*)*',
    name: 'not-found',
    component: () => import('@/views/not-found/NotFoundView.vue'),
    meta: { title: 'Page not found' },
  },
]

export const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes,
})

router.beforeEach(to => decideNavigation(to, useAuthStore().isAuthenticated))

router.afterEach((to, _from, failure) => {
  // Someone who chose to keep editing is still on the old page.
  if (failure)
    return
  document.title = to.meta.title ? `${to.meta.title} · Team Docs` : 'Team Docs'
})
