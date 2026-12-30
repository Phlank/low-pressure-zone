import { useAuthStore } from '@/stores/authStore'
import { createRouter, createWebHistory } from 'vue-router'
import { Routes } from './routes'
import { roles, type Role } from '@/constants/roles.ts'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/', component: () => import('@/components/views/home/HomeView.vue') },
    { path: '/user/login', component: () => import('@/components/views/user/LoginView.vue') },
    {
      path: '/user/twoFactor',
      component: () => import('@/components/views/user/TwoFactorView.vue')
    },
    {
      path: '/user/register',
      component: () => import('@/components/views/user/RegisterView.vue'),
      props: (route) => ({ context: route.query.context })
    },
    {
      path: '/user/resendInvite',
      component: () => import('@/components/views/user/ResendInviteView.vue')
    },
    {
      path: '/user/resetPassword/request',
      component: () => import('@/components/views/user/ResetPasswordRequestView.vue')
    },
    {
      path: '/user/resetPassword',
      component: () => import('@/components/views/user/ResetPasswordView.vue'),
      props: (route) => ({ context: route.query.context })
    },
    {
      path: '/dashboard',
      component: () => import('@/components/views/dashboard/DashboardView.vue'),
      children: [
        {
          path: '',
          name: 'Welcome',
          component: () => import('@/components/views/dashboard/DashboardWelcomeView.vue')
        },
        {
          path: 'schedules',
          name: 'Schedules',
          component: () =>
            import('@/components/views/dashboard/schedules/DashboardSchedulesView.vue')
        },
        {
          path: 'communities',
          name: 'Communities',
          component: () =>
            import('@/components/views/dashboard/communities/DashboardCommunitiesView.vue'),
          meta: { auth: true, roles: [roles.admin, roles.organizer] }
        },
        {
          path: 'performers',
          name: 'Performers',
          component: () =>
            import('@/components/views/dashboard/performers/DashboardPerformersView.vue')
        },
        {
          path: 'broadcasts',
          name: 'Broadcasts',
          component: () =>
            import('@/components/views/dashboard/broadcasts/DashboardBroadcastsView.vue')
        },
        {
          path: 'background-approvals',
          name: 'Background approvals',
          component: () => import('@/components/views/dashboard/BackgroundApprovalsView.vue'),
          meta: { auth: true, roles: [roles.admin, roles.organizer] }
        },
        {
          path: 'streaming',
          name: 'Streaming',
          component: () =>
            import('@/components/views/dashboard/streaming/DashboardStreamingView.vue')
        },
        {
          path: 'users',
          name: 'Users',
          component: () => import('@/components/views/dashboard/users/DashboardUsersView.vue'),
          meta: { auth: true, roles: [roles.admin, roles.organizer] }
        }
      ],
      meta: {
        auth: true
      }
    },
    {
      path: '/admin',
      component: () => import('@/components/views/admin/AdminView.vue'),
      children: [
        {
          path: '',
          name: 'Content Areas',
          component: () => import('@/components/views/admin/content-areas/ContentAreasView.vue'),
          meta: { auth: true, roles: [roles.admin] }
        },
        {
          path: 'news',
          name: 'News',
          component: () => import('@/components/views/admin/news/NewsView.vue'),
          meta: { auth: true, roles: [roles.admin] }
        }
      ],
      meta: {
        auth: true,
        roles: [roles.admin]
      }
    }
  ]
})

router.beforeEach(async (to) => {
  const authStore = useAuthStore()
  const meta = to.meta as { auth?: boolean; roles?: Role[] }
  if (!meta.auth) {
    return
  }

  await authStore.initializeAsync()
  if (!authStore.isLoggedIn) {
    return Routes.Login
  }

  const allowedRoles = (meta.roles ?? [])
  if (allowedRoles.length === 0 || authStore.isInAnyRoles(...allowedRoles)) {
    return
  }

  return Routes.Home
})

export default router
