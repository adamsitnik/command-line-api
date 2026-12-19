#!/usr/bin/env bash

_mycommand() {

    cur="${COMP_WORDS[COMP_CWORD]}" 
    prev="${COMP_WORDS[COMP_CWORD-1]}" 
    COMPREPLY=()
    local quote='' escaped=false completion_prefix='' char next index
    for ((index = 0; index < ${#cur}; index++)); do
        char="${cur:index:1}"
        if [[ $quote == "'" ]]; then
            if [[ $char == "'" ]]; then quote=''; else completion_prefix+="$char"; fi
            continue
        fi
        if [[ $escaped == true ]]; then
            completion_prefix+="$char"
            escaped=false
            continue
        fi
        if [[ $quote == '"' ]]; then
            if [[ $char == '"' ]]; then quote=''; continue; fi
            if [[ $char == '\' && $((index + 1)) -lt ${#cur} ]]; then
                next="${cur:index+1:1}"
                case $next in '"'|\\|'$'|'`') escaped=true; continue;; esac
            fi
            completion_prefix+="$char"
            continue
        fi
        if [[ $char == '\' ]]; then escaped=true; continue; fi
        case $char in
            "'"|'"') quote=$char;;
            *) completion_prefix+="$char";;
        esac
    done
    if [[ $escaped == true ]]; then completion_prefix+='\'; fi
    
    opts=''\''subcommand'\'''
    
    if [[ $COMP_CWORD == "1" ]]; then
        while IFS= read -r completion; do if [[ $quote == "'" ]]; then completion=${completion//\'/"'\\''"}; elif [[ $quote == '"' ]]; then completion=${completion//\\/"\\\\"}; completion=${completion//\$/"\\\$"}; completion=${completion//\`/"\\\`"}; completion=${completion//\"/"\\\""}; elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then printf -v completion '%q' "$completion"; fi; COMPREPLY+=("$completion"); done < <(compgen -W "$opts" -- "$cur")
        local -a unique_completions=()
for completion in "${COMPREPLY[@]}"; do
    local duplicate=false
    for existing in "${unique_completions[@]}"; do
        if [[ "$existing" == "$completion" ]]; then
            duplicate=true
            break
        fi
    done
    if [[ "$duplicate" == false ]]; then
        unique_completions+=("$completion")
    fi
done
COMPREPLY=("${unique_completions[@]}")
        return
    fi
    
    case ${COMP_WORDS[1]} in
        (subcommand)
            _mycommand_subcommand 2
            return
            ;;
            
    esac
    
    while IFS= read -r completion; do if [[ $quote == "'" ]]; then completion=${completion//\'/"'\\''"}; elif [[ $quote == '"' ]]; then completion=${completion//\\/"\\\\"}; completion=${completion//\$/"\\\$"}; completion=${completion//\`/"\\\`"}; completion=${completion//\"/"\\\""}; elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then printf -v completion '%q' "$completion"; fi; COMPREPLY+=("$completion"); done < <(compgen -W "$opts" -- "$cur")
    local -a unique_completions=()
for completion in "${COMPREPLY[@]}"; do
    local duplicate=false
    for existing in "${unique_completions[@]}"; do
        if [[ "$existing" == "$completion" ]]; then
            duplicate=true
            break
        fi
    done
    if [[ "$duplicate" == false ]]; then
        unique_completions+=("$completion")
    fi
done
COMPREPLY=("${unique_completions[@]}")
}

_mycommand_subcommand() {

    cur="${COMP_WORDS[COMP_CWORD]}" 
    prev="${COMP_WORDS[COMP_CWORD-1]}" 
    COMPREPLY=()
    local quote='' escaped=false completion_prefix='' char next index
    for ((index = 0; index < ${#cur}; index++)); do
        char="${cur:index:1}"
        if [[ $quote == "'" ]]; then
            if [[ $char == "'" ]]; then quote=''; else completion_prefix+="$char"; fi
            continue
        fi
        if [[ $escaped == true ]]; then
            completion_prefix+="$char"
            escaped=false
            continue
        fi
        if [[ $quote == '"' ]]; then
            if [[ $char == '"' ]]; then quote=''; continue; fi
            if [[ $char == '\' && $((index + 1)) -lt ${#cur} ]]; then
                next="${cur:index+1:1}"
                case $next in '"'|\\|'$'|'`') escaped=true; continue;; esac
            fi
            completion_prefix+="$char"
            continue
        fi
        if [[ $char == '\' ]]; then escaped=true; continue; fi
        case $char in
            "'"|'"') quote=$char;;
            *) completion_prefix+="$char";;
        esac
    done
    if [[ $escaped == true ]]; then completion_prefix+='\'; fi
    
    opts=''\''nested'\'''
    
    if [[ $COMP_CWORD == "$1" ]]; then
        while IFS= read -r completion; do if [[ $quote == "'" ]]; then completion=${completion//\'/"'\\''"}; elif [[ $quote == '"' ]]; then completion=${completion//\\/"\\\\"}; completion=${completion//\$/"\\\$"}; completion=${completion//\`/"\\\`"}; completion=${completion//\"/"\\\""}; elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then printf -v completion '%q' "$completion"; fi; COMPREPLY+=("$completion"); done < <(compgen -W "$opts" -- "$cur")
        local -a unique_completions=()
for completion in "${COMPREPLY[@]}"; do
    local duplicate=false
    for existing in "${unique_completions[@]}"; do
        if [[ "$existing" == "$completion" ]]; then
            duplicate=true
            break
        fi
    done
    if [[ "$duplicate" == false ]]; then
        unique_completions+=("$completion")
    fi
done
COMPREPLY=("${unique_completions[@]}")
        return
    fi
    
    case ${COMP_WORDS[$1]} in
        (nested)
            _mycommand_subcommand_nested $(($1+1))
            return
            ;;
            
    esac
    
    while IFS= read -r completion; do if [[ $quote == "'" ]]; then completion=${completion//\'/"'\\''"}; elif [[ $quote == '"' ]]; then completion=${completion//\\/"\\\\"}; completion=${completion//\$/"\\\$"}; completion=${completion//\`/"\\\`"}; completion=${completion//\"/"\\\""}; elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then printf -v completion '%q' "$completion"; fi; COMPREPLY+=("$completion"); done < <(compgen -W "$opts" -- "$cur")
    local -a unique_completions=()
for completion in "${COMPREPLY[@]}"; do
    local duplicate=false
    for existing in "${unique_completions[@]}"; do
        if [[ "$existing" == "$completion" ]]; then
            duplicate=true
            break
        fi
    done
    if [[ "$duplicate" == false ]]; then
        unique_completions+=("$completion")
    fi
done
COMPREPLY=("${unique_completions[@]}")
}

_mycommand_subcommand_nested() {

    cur="${COMP_WORDS[COMP_CWORD]}" 
    prev="${COMP_WORDS[COMP_CWORD-1]}" 
    COMPREPLY=()
    local quote='' escaped=false completion_prefix='' char next index
    for ((index = 0; index < ${#cur}; index++)); do
        char="${cur:index:1}"
        if [[ $quote == "'" ]]; then
            if [[ $char == "'" ]]; then quote=''; else completion_prefix+="$char"; fi
            continue
        fi
        if [[ $escaped == true ]]; then
            completion_prefix+="$char"
            escaped=false
            continue
        fi
        if [[ $quote == '"' ]]; then
            if [[ $char == '"' ]]; then quote=''; continue; fi
            if [[ $char == '\' && $((index + 1)) -lt ${#cur} ]]; then
                next="${cur:index+1:1}"
                case $next in '"'|\\|'$'|'`') escaped=true; continue;; esac
            fi
            completion_prefix+="$char"
            continue
        fi
        if [[ $char == '\' ]]; then escaped=true; continue; fi
        case $char in
            "'"|'"') quote=$char;;
            *) completion_prefix+="$char";;
        esac
    done
    if [[ $escaped == true ]]; then completion_prefix+='\'; fi
    
    opts=''
    
    if [[ $COMP_CWORD == "$1" ]]; then
        while IFS= read -r completion; do if [[ $quote == "'" ]]; then completion=${completion//\'/"'\\''"}; elif [[ $quote == '"' ]]; then completion=${completion//\\/"\\\\"}; completion=${completion//\$/"\\\$"}; completion=${completion//\`/"\\\`"}; completion=${completion//\"/"\\\""}; elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then printf -v completion '%q' "$completion"; fi; COMPREPLY+=("$completion"); done < <(compgen -W "$opts" -- "$cur")
        local -a unique_completions=()
for completion in "${COMPREPLY[@]}"; do
    local duplicate=false
    for existing in "${unique_completions[@]}"; do
        if [[ "$existing" == "$completion" ]]; then
            duplicate=true
            break
        fi
    done
    if [[ "$duplicate" == false ]]; then
        unique_completions+=("$completion")
    fi
done
COMPREPLY=("${unique_completions[@]}")
        return
    fi
    
    while IFS= read -r completion; do if [[ $quote == "'" ]]; then completion=${completion//\'/"'\\''"}; elif [[ $quote == '"' ]]; then completion=${completion//\\/"\\\\"}; completion=${completion//\$/"\\\$"}; completion=${completion//\`/"\\\`"}; completion=${completion//\"/"\\\""}; elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then printf -v completion '%q' "$completion"; fi; COMPREPLY+=("$completion"); done < <(compgen -W "$opts" -- "$cur")
    local -a unique_completions=()
for completion in "${COMPREPLY[@]}"; do
    local duplicate=false
    for existing in "${unique_completions[@]}"; do
        if [[ "$existing" == "$completion" ]]; then
            duplicate=true
            break
        fi
    done
    if [[ "$duplicate" == false ]]; then
        unique_completions+=("$completion")
    fi
done
COMPREPLY=("${unique_completions[@]}")
}



complete -F _mycommand mycommand