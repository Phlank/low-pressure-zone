export interface GridActionEmits {
  create: []
  download: []
  archive: []
  edit: []
  delete: []
  info: []
  resend: []
  clipboard: []
  disconnect: []
  disable: []
  enable: []
  preview: [event: MouseEvent]
  approve: []
  deny: []
}

export interface GridAction {
  name: string
  icon: string
  severity: 'success' | 'danger' | 'secondary' | 'info'
  emit: keyof GridActionEmits
}

export const gridActions = {
  create: {
    name: 'Create',
    icon: 'pi pi-plus',
    severity: 'success',
    emit: 'create'
  } as GridAction,
  download: {
    name: 'Download',
    icon: 'pi pi-download',
    severity: 'info',
    emit: 'download'
  } as GridAction,
  archive: {
    name: 'Upload',
    icon: 'pi pi-cloud',
    severity: 'info',
    emit: 'archive'
  } as GridAction,
  edit: {
    name: 'Edit',
    icon: 'pi pi-pencil',
    severity: 'secondary',
    emit: 'edit'
  } as GridAction,
  delete: {
    name: 'Delete',
    icon: 'pi pi-trash',
    severity: 'danger',
    emit: 'delete'
  } as GridAction,
  info: {
    name: 'Info',
    icon: 'pi pi-info',
    severity: 'info',
    emit: 'info'
  } as GridAction,
  resend: {
    name: 'Resend',
    icon: 'pi pi-envelope',
    severity: 'secondary',
    emit: 'resend'
  } as GridAction,
  clipboard: {
    name: 'Copy',
    icon: 'pi pi-clipboard',
    severity: 'secondary',
    emit: 'clipboard'
  } as GridAction,
  disconnect: {
    name: 'Disconnect',
    icon: 'pi pi-eject',
    severity: 'danger',
    emit: 'disconnect'
  } as GridAction,
  disable: {
    name: 'Disable',
    icon: 'pi pi-lock',
    severity: 'danger',
    emit: 'disable'
  } as GridAction,
  enable: {
    name: 'Enable',
    icon: 'pi pi-lock-open',
    severity: 'success',
    emit: 'enable'
  } as GridAction,
  preview: {
    name: 'Preview',
    icon: 'pi pi-eye',
    severity: 'secondary',
    emit: 'preview'
  } as GridAction,
  approve: {
    name: 'Approve',
    icon: 'pi pi-check',
    severity: 'success',
    emit: 'approve'
  } as GridAction,
  deny: {
    name: 'Deny',
    icon: 'pi pi-times',
    severity: 'danger',
    emit: 'deny'
  } as GridAction
}
