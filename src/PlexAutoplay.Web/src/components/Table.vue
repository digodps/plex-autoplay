<script setup lang="ts">
import { ref, computed } from 'vue'
import { useI18n } from 'vue-i18n'
import Icon from './Icon.vue'

interface Column<T> {
  key: string
  label: string
  sortable?: boolean
  render?: (row: T) => any
  class?: string
}

interface Props<T> {
  columns: Column<T>[]
  rows: T[]
  loading?: boolean
  emptyMessage?: string
  sortKey?: string
  sortOrder?: 'asc' | 'desc'
  onSort?: (key: string) => void
  pagination?: {
    page: number
    pageSize: number
    total: number
    onPageChange: (page: number) => void
    onPageSizeChange: (size: number) => void
  }
  rowKey: (row: T) => string
  striped?: boolean
}

const props = withDefaults(defineProps<Props<any>>(), {
  loading: false,
  emptyMessage: 'common.noData',
  striped: true,
  sortKey: '',
  sortOrder: 'asc',
  pagination: undefined,
})

const emit = defineEmits<{
  sort: [key: string]
  'page-change': [page: number]
  'page-size-change': [size: number]
}>()

const localSortKey = ref(props.sortKey)
const localSortOrder = ref(props.sortOrder)

const { t } = useI18n()

function getEmptyIcon() {
  return 'Database'
}

function handleSort(key: string) {
  if (!props.columns.find(c => c.key === key)?.sortable) return

  if (localSortKey.value === key) {
    localSortOrder.value = localSortOrder.value === 'asc' ? 'desc' : 'asc'
  } else {
    localSortKey.value = key
    localSortOrder.value = 'asc'
  }
  emit('sort', key)
}

function getSortIcon(key: string) {
  if (localSortKey.value !== key) return 'ArrowUpDown'
  return localSortOrder.value === 'asc' ? 'ArrowUp' : 'ArrowDown'
}
</script>

<template>
  <div class="table-container">
    <table class="table" v-if="rows.length > 0">
      <thead>
        <tr>
          <th
            v-for="col in columns"
            :key="col.key"
            :class="[col.class, col.sortable ? 'cursor-pointer select-none' : '']"
            @click="col.sortable && handleSort(col.key)"
          >
            <div class="flex items-center gap-1.5">
              <span>{{ col.label }}</span>
              <Icon
                v-if="col.sortable"
                :name="getSortIcon(col.key)"
                :size="14"
                class="text-text-muted"
              />
            </div>
          </th>
        </tr>
      </thead>
      <tbody>
        <tr
          v-for="row in rows"
          :key="rowKey(row)"
          :class="striped ? '' : ''"
        >
          <td
            v-for="col in columns"
            :key="col.key"
            :class="col.class"
          >
            <component
              v-if="col.render"
              :is="col.render(row)"
            />
            <span v-else>{{ row[col.key as keyof typeof row] }}</span>
          </td>
        </tr>
      </tbody>
    </table>

    <div v-else class="empty-state">
      <Icon :name="getEmptyIcon()" class="empty-state-icon" />
      <p>{{ emptyMessage }}</p>
    </div>

    <!-- Pagination -->
    <div v-if="pagination" class="flex items-center justify-between mt-4 pt-4 border-t border-border-faint">
      <div class="text-sm text-text-secondary">
        {{ t('common.page') }} {{ pagination.page }} {{ t('common.of') }} {{ Math.ceil(pagination.total / pagination.pageSize) }}
        <span class="mx-2">|</span>
        {{ pagination.total }} {{ t('common.itemsPerPage').toLowerCase() }}
      </div>

      <div class="flex items-center gap-2">
        <select
          class="input select-chevron-custom w-auto py-1.5"
          v-model="pagination.pageSize"
          @change="emit('page-size-change', Number(pagination.pageSize))"
        >
          <option value="10">10</option>
          <option value="25">25</option>
          <option value="50">50</option>
          <option value="100">100</option>
        </select>

        <button
          class="btn btn-secondary btn-sm"
          :disabled="pagination.page === 1"
          @click="emit('page-change', pagination.page - 1)"
        >
          <Icon name="ChevronLeft" :size="16" />
        </button>

        <button
          class="btn btn-secondary btn-sm"
          :disabled="pagination.page >= Math.ceil(pagination.total / pagination.pageSize)"
          @click="emit('page-change', pagination.page + 1)"
        >
          <Icon name="ChevronRight" :size="16" />
        </button>
      </div>
    </div>
  </div>
</template>